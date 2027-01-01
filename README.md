# Lumia.Auth

Servidor central de autenticação (OAuth 2.0 / OpenID Connect) das aplicações Lumia.

## Projetos

| Projeto | Conteúdo |
|---|---|
| `Application` | Casos de uso |
| `Persistence` | PostgreSQL e EF Core |
| `Server` | Host: registro, login, saúde e o comando `migrar`; OpenID nas próximas etapas |

## Requisitos

- .NET 11
- Docker (banco local e testes)

## Rodar

```bash
cp .env.example .env    # preencha a senha
set -a; source .env; set +a
docker compose up -d
dotnet run --project Server -- migrar   # cria ou atualiza as tabelas
dotnet run --project Server             # http://localhost:5100
curl -i http://localhost:5100/health/ready   # 200 Healthy
```

## Testar

```bash
dotnet test
```

Os testes sobem o próprio PostgreSQL em contêiner; basta o Docker estar em execução.

O GitHub Actions roda os mesmos testes em cada pull request e na `main` (`.github/workflows/ci.yml`).

## Migrations

```bash
dotnet tool restore
set -a; source .env; set +a
dotnet ef migrations add NomeDaMigration --project Persistence --startup-project Server --output-dir Migrations
```

## Decisões

Em [Docs/ADRs](Docs/ADRs).
