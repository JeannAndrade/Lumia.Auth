#!/bin/sh
# Aplica as migrations. Idempotente: sem migrations pendentes, nada é alterado.
# Qualquer falha encerra o script com código diferente de zero (set -e).
set -eu

echo "[migrations] Aplicando migrations (AuthDbContext)..."
/app/efbundle-auth
echo "[migrations] Concluído."
