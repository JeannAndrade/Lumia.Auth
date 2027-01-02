# Lumia.Auth

Servidor central de autenticação (OAuth 2.0 / OpenID Connect) das aplicações Lumia.

## Projetos

| Projeto | Conteúdo |
|---|---|
| `Application` | Casos de uso |
| `Persistence` | PostgreSQL e EF Core |
| `Server` | Host: registro, login e saúde; OpenID nas próximas etapas |

## Requisitos

- .NET 11
- Docker (banco local e testes)

## Rodar

```bash
cp .env.example .env            # preencha a senha
docker compose up --build -d    # banco, migrations e servidor em http://localhost:5100
```

O banco não é publicado: só o servidor e o container `migrations` o acessam. Para consultá-lo:

```bash
docker compose exec db sh -c 'psql -U "$POSTGRES_USER" -d "$POSTGRES_DB"'
```

## Testar

```bash
dotnet test
```

Os testes sobem o próprio PostgreSQL em contêiner; basta o Docker estar em execução.

O GitHub Actions roda os mesmos testes em cada pull request e na `main` (`.github/workflows/ci.yml`).

## Migrations

A cada mudança de modelo, crie a migration e faça o commit dela. O comando não conecta ao banco, mas
exige as variáveis do `.env`:

```bash
dotnet tool restore
dotnet restore
set -a; source .env; set +a
dotnet ef migrations add NomeDaMigration --project Persistence --startup-project Persistence
```

Quem aplica é o container `migrations`, antes de o servidor subir. Se falhar, o servidor não sobe
(`docker compose logs migrations`).

## Decisões

Em [Docs/ADRs](Docs/ADRs).
