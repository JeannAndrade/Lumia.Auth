# Lumia.Auth

Servidor central de autenticação (OAuth 2.0 / OpenID Connect) das aplicações Lumia.

## Projetos

| Projeto | Conteúdo |
|---|---|
| `Application` | Casos de uso |
| `Persistence` | PostgreSQL e EF Core |
| `Server` | Host: saúde agora; telas, OpenID e comandos nas próximas etapas |

## Requisitos

- .NET 11
- Docker (banco local e testes)

## Rodar

```bash
cp .env.example .env    # preencha a senha
set -a; source .env; set +a
docker compose up -d
dotnet run --project Server
curl -i http://localhost:5100/health/ready   # 200 Healthy
```

## Testar

```bash
dotnet test
```

Os testes sobem o próprio PostgreSQL em contêiner; basta o Docker estar em execução.

O GitHub Actions roda os mesmos testes em cada pull request e na `main` (`.github/workflows/ci.yml`).

## Cuidado

Com `ASPNETCORE_ENVIRONMENT=Development`, o `Lumia.Foundation.EFRepository` 0.16.0 escreve no console a string de conexão **com a senha**.
