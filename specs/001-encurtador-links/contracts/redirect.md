# Contrato: Acessar link curto (redirect)

`GET /{code}`

Leva o visitante ao destino e conta o acesso. Sem tela intermediária (FR-005).

## Parâmetros

| Parâmetro | Origem | Regras |
|---|---|---|
| `code` | path | caso-sensível; exatamente como criado |

## Responses

### 302 Found — link válido

`Location: <DestinationUrl>` e incremento atômico do contador **no mesmo acesso** (D1,
D4). Sem corpo relevante.

Cache: resposta não deve ser cacheada de forma permanente (sem `301`); cabeçalho
`Cache-Control: no-store` recomendado para garantir contagem de cada acesso (SC-004).

### 404 Not Found — código inexistente

Corpo legível em português (HTML simples ou texto), por exemplo:

> Este link não existe ou foi digitado incorretamente.

O contador de nenhum link é alterado.

### 410 Gone — link expirado

Corpo legível em português, **distinto** do 404, por exemplo:

> Este link expirou e não está mais disponível.

O contador **não** é incrementado (RN-3).

## Casos de teste (integração)

1. Acessar código válido → 302 com `Location` exato da URL de destino.
2. Acessar 3× o mesmo link → contador vai a 3 (repetições contam, FR-006).
3. Acessar código `promo` quando existe apenas `Promo` → 404 inexistente.
4. Acessar código inexistente → 404 com mensagem de link inexistente.
5. Acessar link cujo `ExpiresAt` já passou → 410 com mensagem de link expirado, contador
   inalterado antes/depois.
6. Acessar link no exato instante de expiração → 410 (fronteira `<=`, D7).
7. Acessos simultâneos ao mesmo link → contador final = número total de acessos válidos.
