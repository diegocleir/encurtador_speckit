# Data Model: Encurtador de Links

Uma entidade única. Campos em inglês (convenção V da constituição para código);
comportamentos derivados dos requisitos da [spec](spec.md).

## Entidade: ShortLink

Representa um link encurtado. Identidade = `Code` (não há Id sintético).

| Campo | Tipo (C#) | Tipo (PostgreSQL) | Regras |
|---|---|---|---|
| `Code` | `string` | `text`, PK + UNIQUE | 4–20 chars alfanuméricos quando personalizado; 7 quando automático. Caso-sensível (comparação `=`). Imutável, nunca reutilizado (RN-1). |
| `DestinationUrl` | `string` | `text` | Obrigatória; esquema http/https (FR-010); ≤ 2048 chars (FR-011); host ≠ host público do encurtador (RN-5). Imutável (edição fora de escopo). |
| `AccessCount` | `long` | `bigint`, default 0 | Incremento atômico por acesso válido (D4); NUNCA diminui (RN-4/FR-006). |
| `ExpiresAt` | `DateTimeOffset?` | `timestamptz`, null | Opcional; na criação deve ser > agora (FR-013); acesso permitido apenas enquanto `ExpiresAt > agora` (FR-007, D7). |
| `CreatedAt` | `DateTimeOffset` | `timestamptz` | Registro de criação em UTC; útil para auditoria/ordenação. |

## Estados do ciclo de vida

```text
[criação] → Ativo ──(agora ≥ ExpiresAt)──> Expirado
```

- **Ativo**: redireciona e conta acessos. Estado inicial de todo link criado.
- **Expirado**: não redireciona, não conta acesso, responde 410 (D2). Estado terminal —
  link expirado NUNCA volta a funcionar e seu código NUNCA é reutilizado (RN-1).
  Seu histórico (contador e destino) permanece consultável (FR-008).
- Links sem `ExpiresAt` nunca expiram.
- Não existe exclusão nem desativação manual (fora de escopo).

## Regras de validação na criação (serviço de aplicação)

1. `DestinationUrl` obrigatória, esquema http/https, ≤ 2048 chars, host ≠ encurtador (D8).
2. `Code` ausente → gerar 7 alfanuméricos com retry sobre colisão (D5).
3. `Code` presente → validar `^[A-Za-z0-9]{4,20}$`; duplicado (inclusive expirado/existente
   ativo) → conflito 409 (D3, RN-1).
4. `ExpiresAt` presente → validar > agora (UTC).

## Índices

- PK em `Code` (cluster implícito no PostgreSQL = índice B-tree) — toda consulta, redirect
  incluso, é por `Code`; nenhum índice adicional é necessário no MVP.

## Nota de mapeamento EF Core

- `ShortLink` configurado via `IEntityTypeConfiguration` (fluent) em Infrastructure;
  domínio livre de atributos do EF.
- Navegação rastreada desligada nos caminhos quentes: redirect e stats usam
  `AsNoTracking`; incremento usa `ExecuteUpdateAsync` (D4).
