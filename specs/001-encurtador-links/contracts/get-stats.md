# Contrato: Consultar total de acessos

`GET /links/{code}/stats`

Retorna o total acumulado de acessos de um link. Público: nenhuma autenticação (FR-008).

## Parâmetros

| Parâmetro | Origem | Regras |
|---|---|---|
| `code` | path | caso-sensível; exatamente como criado |

## Responses

### 200 OK

```json
{
  "code": "Promo2026",
  "url": "https://exemplo.com/pagina/muito/long",
  "accessCount": 42,
  "expiresAt": "2026-12-31T23:59:59Z",
  "expired": false
}
```

- `expiresAt`: `null` quando o link não tem expiração.
- `expired`: derivado de `ExpiresAt <= agora`; links expirados seguem retornando 200 com
  `expired: true` (histórico permanece consultável, RN-1 + FR-008).

### 404 Not Found — código inexistente

ProblemDetails em português (consumidor de API, não visitante do redirect):

```json
{
  "type": "https://tools.ietf.org/html/rfc9110#section-15.5.5",
  "title": "Link não encontrado",
  "status": 404,
  "detail": "Nenhum link existe com o código 'abc123'."
}
```

## Casos de teste (integração)

1. Consultar link recém-criado → 200 com `accessCount` 0.
2. Acessar o link N vezes e consultar → 200 com `accessCount` N.
3. Consultar após tentativas de acesso a link expirado → contador reflete apenas os
   acessos válidos feitos antes da expiração.
4. Consultar código inexistente → 404 problem details.
5. Consultar `promo` existindo `Promo` → 404 (caso-sensível).
6. Consultar link expirado → 200 com `expired: true` e contador preservado.
