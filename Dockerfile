# ---------------------------------------------------------------------------
# Build: restaura as dependências em camada separada para aproveitar o cache.
# ---------------------------------------------------------------------------
FROM mcr.microsoft.com/dotnet/sdk:11.0 AS build
WORKDIR /source

COPY global.json Directory.Build.props Directory.Packages.props ./
COPY Application/Application.csproj Application/
COPY Persistence/Persistence.csproj Persistence/
COPY Server/Server.csproj Server/

RUN dotnet restore Server/Server.csproj

COPY . .

FROM build AS publish-server
RUN dotnet publish Server/Server.csproj -c Release -o /app --no-restore

# ---------------------------------------------------------------------------
# Migration bundle: executável autossuficiente gerado no build.
# ---------------------------------------------------------------------------
FROM build AS migrations-build
ARG TARGETARCH

# Valores fictícios de design-time: gerar o bundle não conecta ao banco.
# Na execução, o container recebe a configuração real pelo compose.yaml.
ENV LUMIA_AUTH_DB_HOST=localhost \
  LUMIA_AUTH_DB_PORT=5432 \
  LUMIA_AUTH_DB_USER=build-user \
  LUMIA_AUTH_DB_PASS=build-password \
  LUMIA_AUTH_DB_NAME=build-database

RUN dotnet tool install --tool-path /tools dotnet-ef --version 11.0.1

RUN case "$TARGETARCH" in \
  amd64) echo linux-x64 ;; \
  arm64) echo linux-arm64 ;; \
  *) echo "Arquitetura não suportada: $TARGETARCH" >&2; exit 1 ;; \
  esac > /tmp/rid

RUN /tools/dotnet-ef migrations bundle \
  --project Persistence/Persistence.csproj \
  --startup-project Persistence/Persistence.csproj \
  --context AuthDbContext \
  --configuration Release \
  --self-contained -r "$(cat /tmp/rid)" \
  --output /bundles/efbundle-auth \
  --force

# ---------------------------------------------------------------------------
# Imagem do migrador
# ---------------------------------------------------------------------------
FROM mcr.microsoft.com/dotnet/runtime-deps:11.0 AS migrations
WORKDIR /app

# O bundle extrai bibliotecas nativas ao iniciar; /tmp é gravável pelo usuário não-root.
ENV DOTNET_BUNDLE_EXTRACT_BASE_DIR=/tmp/dotnet-bundle

COPY --from=migrations-build --chmod=0555 /bundles/ ./
COPY --chmod=0555 docker/migrate.sh /usr/local/bin/migrate

USER $APP_UID
ENTRYPOINT ["migrate"]

# ---------------------------------------------------------------------------
# Imagem do servidor
# ---------------------------------------------------------------------------
FROM mcr.microsoft.com/dotnet/aspnet:11.0 AS server
WORKDIR /app

ENV ASPNETCORE_URLS=http://+:8080

# Únicas pastas graváveis pelo usuário não-root. Os volumes herdam este dono na primeira montagem.
RUN mkdir -p /app/logs /app/chaves /home/app/.aspnet/DataProtection-Keys \
  && chown -R "$APP_UID" /app/logs /app/chaves /home/app/.aspnet

COPY --from=publish-server /app ./
COPY --chmod=0555 docker/healthcheck.sh /usr/local/bin/healthcheck

EXPOSE 8080
USER $APP_UID

HEALTHCHECK --interval=10s --timeout=5s --start-period=30s --start-interval=2s --retries=5 \
  CMD ["healthcheck", "8080", "/health/ready"]

ENTRYPOINT ["dotnet", "Server.dll"]
