# Lumia.Auth

Servidor central de autenticação (OAuth 2.0 / OpenID Connect) das aplicações Lumia.

## Projetos

| Projeto | Conteúdo |
|---|---|
| `Application` | Casos de uso |
| `Persistence` | PostgreSQL e EF Core |
| `Server` | Host: registro, login, OpenID Connect e saúde |

## Requisitos

- .NET 11
- Docker (banco local e testes)

## Rodar

```bash
cp .env.example .env            # preencha a senha
docker compose up --build -d    # banco, migrations, servidor e Caddy
```

Endereço: <https://auth.lumia.internal>

### Nome e certificado (uma vez por máquina)

1. No Windows, como administrador, acrescente em `C:\Windows\System32\drivers\etc\hosts`:
   `127.0.0.1 auth.lumia.internal`
2. Com o compose no ar, copie o certificado da autoridade do Caddy:
   `docker compose cp caddy:/data/caddy/pki/authorities/local/root.crt ./caddy-root.crt`
3. No PowerShell do Windows, como administrador, na pasta do arquivo:
   `certutil -addstore -f Root caddy-root.crt`
4. Feche e abra o navegador (o Firefox usa uma lista própria de certificados).

Outros aparelhos da rede precisam da entrada no hosts, apontando para o IP desta máquina, e do certificado.

### Cadastrar um sistema

Edite `sistemas.json`, crie no `.env` a variável do segredo (32 caracteres ou mais, por exemplo
`openssl rand -hex 32`) e rode `docker compose up -d --force-recreate server`.

```json
{
  "Sistemas": [
    {
      "Id": "vault",
      "Nome": "Vault",
      "Api": "vault-api",
      "VariavelDoSegredo": "LUMIA_AUTH_SEGREDO_VAULT",
      "RedirectUris": ["https://vault.lumia.internal/signin-oidc"],
      "PostLogoutRedirectUris": ["https://vault.lumia.internal/signout-callback-oidc"]
    }
  ]
}
```

O arquivo é a fonte da verdade: um sistema retirado dele é apagado, com seus tokens.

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
