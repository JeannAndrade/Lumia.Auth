# ADR 0002 — Migrations por bundle, em container dedicado

- **Status:** Aceita
- **Data:** 2027-01-02

## Decisão

Mesmo padrão do Vault (ADR 0001 de lá): a migration é criada manualmente a cada mudança de modelo, o build
da imagem gera um *migration bundle* e o serviço `migrations` do compose o executa antes do servidor.

## Alternativas consideradas

- Comando `migrar` no servidor: menos Docker, mas foge do padrão dos outros projetos.
- `Database.Migrate()` na subida: o servidor passaria a alterar o banco, com corrida entre réplicas.

## Consequências

- Falha na migration impede o servidor de subir.
- Build mais lento.
- Migrations e servidor usam o mesmo usuário de banco (separar exigiria outro usuário).
