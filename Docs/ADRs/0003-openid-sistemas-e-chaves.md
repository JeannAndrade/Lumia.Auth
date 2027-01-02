# ADR 0003 — OpenID Connect: sistemas, chaves e tokens

- **Status:** Aceita
- **Data:** 2027-01-02
- Complementa o ADR 0003 do Lumia.Foundation.

## Decisões

1. Chaves RSA de assinatura e criptografia geradas na primeira subida, num volume. Perdê-las obriga todos a
   entrar de novo. Não há rotação automática.
2. Sistemas declarados em `sistemas.json`, fora da imagem; o banco espelha o arquivo na subida. Os segredos
   vêm de variáveis de ambiente.
3. O destinatário do token de acesso vem do cadastro do sistema, nunca do pedido.
4. Token de acesso com `sub`, `preferred_username`, `aud` e papéis (a partir da etapa 4). Nome e e-mail vão
   só no token de identidade.
5. Sem tela de consentimento: todos os sistemas são do mesmo dono.
6. Sair revoga autorizações e tokens da conta em todos os sistemas e aparelhos. Tokens de acesso já emitidos
   valem até expirar (15 minutos).
7. Caddy antecipado para esta etapa. O servidor não publica porta e aceita os cabeçalhos do proxy.

## Alternativas consideradas

- Chaves geradas à mão e montadas: mais controle, com um passo manual.
- Liberar HTTP até haver HTTPS: deixaria uma proteção desligada para religar depois.

## Pendências

- Chaves sem criptografia em repouso.
- As APIs precisarão confiar na autoridade certificadora do Caddy (etapa 6).
