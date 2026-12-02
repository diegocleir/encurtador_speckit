# Contrato: Criar link curto

`POST /links`

Cria um link curto para uma URL de destino, com código automático ou personalizado e
expiração opcional.

## Request

```json
{
  "url": "https://exemplo.com/pagina/muito/long",
  "code": "Promo2026",
  "expiresAt": "2026-12-31T23:59:59Z"
}
```

| Campo | Tipo | Obrigatório | Regras |
|---|---|---|---|
| `url` | string | sim | esquema http/https; ≤ 2048 chars; host ≠ host do encurtador |
| `code` | string | não | 4–20 chars, `[A-Za-z0-9]`; caso-sensível; se ausente, gera 7 alfanuméricos |
| `expiresAt` | string (ISO 8601, UTC) | não | deve ser instante futuro |

## Responses

### 201 Created — sucesso

```json
{
  "code": "Promo2026",
  "shortUrl": "https://encurtador.local/Promo2026",
  "url": "https://exemplo.com/pagina/muito/long",
  "accessCount": 0,
  "expiresAt": "2026-12-31T23:59:59Z"
}
```

`shortUrl` montado a partir do endereço público configurado (D8). `accessCount` sempre 0
na criação.

### 400 Bad Request — validação

ProblemDetails, mensagem em português. Um corpo por tipo de falha:

- URL ausente/malformada ou esquema não http/https
- URL com mais de 2048 caracteres
- URL apontando para o próprio encurtador
- `code` fora do formato 4–20 alfanumérico
- `expiresAt` no passado

```json
{
  "type": "https://tools.ietf.org/html/rfc9110#section-15.5.1",
  "title": "Erro de validação",
  "status": 400,
  "detail": "A URL de destino deve usar http ou https."
}
```

### 409 Conflict — código já em uso

Inclui código usado por link expirado (RN-1).

```json
{
  "type": "https://tools.ietf.org/html/rfc9110#section-15.5.10",
  "title": "Código em uso",
  "status": 409,
  "detail": "O código 'Promo2026' já está em uso por outro link."
}
```

## Casos de teste (integração)

1. Criar sem `code` → 201, `code` com 7 chars alfanuméricos, `accessCount` 0.
2. Criar com `code` válido → 201 com exatamente esse código.
3. Criar `promo` existindo `Promo` → 201 (coexistem).
4. Criar com `code` já usado por link ativo → 409.
5. Criar com `code` já usado por link expirado → 409.
6. `url` com esquema `ftp` → 400 problem details.
7. `url` com 2049 caracteres → 400.
8. `url` no mesmo host do serviço → 400.
9. `expiresAt` no passado → 400.
10. Criar duas vezes a mesma `url` sem `code` → dois 201 com códigos distintos.
