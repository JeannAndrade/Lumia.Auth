# ADR 0001 — Contas, sessão e proteção do login

- **Status:** Aceita
- **Data:** 2027-01-01

## Contexto

O servidor central (ADR 0003 do Lumia.Foundation) precisa de registro e login antes do OpenID Connect.
Os usuários do Vault serão migrados com o mesmo `Id` e hash de senha.

## Decisões

1. Entidade `Usuario` própria sobre o ASP.NET Identity, sem `Lumia.Foundation.Auth`, que traz JWT simétrico
   e refresh token que o OpenIddict substitui. Custo: as regras de senha e bloqueio são repetidas.
2. Sem tabelas de roles: o administrador é por sistema e entra com o cadastro de sistemas.
3. Razor Pages próprias, sem `Identity.UI`.
4. As páginas usam `UserManager` e `SignInManager` diretamente; `Application` recebe só regras nossas.
5. Bloqueio de 30 minutos após 3 senhas erradas, com mensagem genérica.
6. Limite por IP no envio de login e registro (10 por minuto, configurável).
7. Sessão com expiração deslizante de 8 horas. O ASP.NET Core só renova o cookie depois de metade do prazo,
   então a inatividade tolerada fica entre 4 e 8 horas.
8. Migrations aplicadas apenas pelo comando `migrar`, nunca na subida do servidor.

## Pendências

- Atrás do Caddy, configurar `ForwardedHeaders`; sem isso, o limite por IP vale para todos juntos (etapa 5).
- Persistir as chaves de proteção de dados em contêiner, ou cada reinício encerra as sessões (etapa 5).
- Não há recuperação de senha (avaliar na etapa 4).
