# Research: Encurtador de Links

Todas as decisões abaixo consolidam padrões consagrados do ecossistema ASP.NET Core e do
domínio de encurtadores; nenhum NEEDS CLARIFICATION permaneceu aberto.

## D1 — Status HTTP do redirecionamento

- **Decision**: `302 Found`.
- **Rationale**: `301 Moved Permanently` é cacheado agressivamente por navegadores e
  proxies — acessos repetidos nem chegariam ao servidor e o contador (FR-006) deixaria de
  medir o total real. `307 Temporary Redirect` preserva método, mas acesso a link curto é
  sempre GET, então `302` comunica a semântica clássica e universalmente entendida.
- **Alternatives considered**: `301` (rejeitado: quebraria a contagem); `307` (rejeitado:
  sem ganho prático para GET); interceptador/página intermediária (rejeitado pela
  própria spec: redirecionamento sem tela intermediária, FR-005).

## D2 — Respostas de erro para o visitante no acesso (GET /{code})

- **Decision**: código inexistente → `404 Not Found`; link expirado → `410 Gone`. Ambos
  com corpo em texto/HTML legível em português (não ProblemDetails), com mensagens
  distintas entre si (FR-015, FR-016).
- **Rationale**: `410 Gone` é a semântica exata de "existiu e não funciona mais",
  distingue-se do `404` e é entendido por clientes e mecanismos de busca. Mensagem
  legível em português atende à spec e à convenção V da constituição.
- **Alternatives considered**: `404` para ambos (rejeitado: a spec exige mensagens e
  situações distinguíveis); ProblemDetails JSON para visitante (rejeitado: o visitante é
  uma pessoa no navegador, não um consumidor de API).

## D3 — Respostas de erro na criação (POST /links)

- **Decision**: erros de validação (URL inválida, >2048 caracteres, código fora do
  formato, expiração no passado, URL auto-referente) → `400 Bad Request` com
  ProblemDetails e mensagem em português; código já em uso → `409 Conflict` com
  ProblemDetails e explicação do motivo (FR-014).
- **Rationale**: a constituição exige 400+ProblemDetails para erro de validação; código
  duplicado não é entrada inválida, é conflito de estado — `409` é a semântica correta e
  ainda carrega ProblemDetails.
- **Alternatives considered**: `400` para duplicado (rejeitado: dilui a distinção
  validação × conflito; o padrão REST reserva 409 para estado conflitante).

## D4 — Incremento do contador sob concorrência

- **Decision**: incremento atômico direto no banco:
  `UPDATE "Links" SET "AccessCount" = "AccessCount" + 1 WHERE "Code" = @code` via
  `ExecuteUpdateAsync` do EF Core.
- **Rationale**: read-modify-write via `SaveChanges` cria janela de lost update entre
  acessos simultâneos ao mesmo link, violando SC-004 (contador exato). O UPDATE atômico
  é uma operação só no PostgreSQL e mantém o caminho de redirect magro (SC-002).
- **Alternatives considered**: incremento em entidade rastreada (rejeitado: race
  condition); token de concorrência otimista com retry (rejeitado: complexidade sem ganho
  — contador não precisa de consistência de leitura, só de adição atômica).

## D5 — Geração de código automático e colisões

- **Decision**: 7 caracteres do alfabeto `[A-Za-z0-9]` via
  `RandomNumberGenerator` (criptograficamente seguro); constraint UNIQUE no banco na
  coluna `Code`; em violação de unicidade (extremamente rara), gerar novo código e tentar
  de novo (até N tentativas).
- **Rationale**: 62^7 ≈ 3,5×10^12 combinações tornam colisão rara, mas a constraint no
  banco é a única garantia real de FR-004/RN-1 sob concorrência; o retry cobre o caso.
  `RandomNumberGenerator` evita previsibilidade de `Random` compartilhado.
- **Alternatives considered**: sequência/base62 de ID do banco (rejeitado: códigos
  sequenciais são enumeráveis e previsíveis); checar existência antes de inserir
  (rejeitado: check-then-act tem race — só a constraint resolve).

## D6 — Caso sensitivo e unicidade de código no PostgreSQL

- **Decision**: coluna `Code` como `text` com constraint UNIQUE padrão; comparações por
  igualdade (`=`), que no PostgreSQL são caso-sensíveis por padrão.
- **Rationale**: FR-003 exige "Promo" ≠ "promo". O comportamento padrão do PostgreSQL já
  é caso-sensível — nenhuma collation especial é necessária.
- **Alternatives considered**: collation case-sensitive explícita (rejeitado: padrão já
  atende); citext (rejeitado: faria o oposto do exigido, tornando caso-insensível).

## D7 — Verificação de expiração

- **Decision**: `DateTimeOffset` UTC (`timestamptz` no PostgreSQL); na criação, recusar
  `ExpiresAt <= agora` (FR-013); no acesso, o link está expirado se `ExpiresAt <= agora`
  (FR-007 — "no instante indicado" o link já não funciona).
- **Rationale**: comparação no banco na própria leitura do redirect evita segunda viagem;
  fronteira `<=` implementa exatamente "deixa de funcionar no instante indicado".
- **Alternatives considered**: `DateTime` com `DateTimeKind.Utc` (rejeitado:
  `DateTimeOffset` deixa o fuso explícito e elimina classe de bugs de `Kind`).

## D8 — Bloqueio de auto-referência (RN-5)

- **Decision**: comparar o *host* da URL de destino com o host do endereço público
  configurado (`BaseUrl` da aplicação, por configuração). Comparação caso-insensível de
  host, ignorando porta padrão.
- **Rationale**: a suposição da spec define a identidade do encurtador pelo endereço
  público publicado; comparar host (não prefixo) evita falsos positivos como
  `https://meuencurtador.com.evil.com`.
- **Alternatives considered**: comparar prefixo string da URL (rejeitado: frágil a
  variações de esquema/caso); lista bloqueada de hosts (rejeitado: fora de escopo —
  configuração única basta para o MVP).

## D9 — Testes de integração com PostgreSQL real

- **Decision**: `WebApplicationFactory` + `Testcontainers.PostgreSql` (um container por
  suíte de integração).
- **Rationale**: constraint UNIQUE caso-sensível, `ExecuteUpdateAsync` e `timestamptz`
  só comportam-se de forma fiel no PostgreSQL real; isso valida FR-004, FR-006 e FR-009
  de verdade.
- **Alternatives considered**: provider InMemory/SQLite (rejeitados: não executam SQL
  bruto nem constraints reais do PostgreSQL); banco compartilhado de dev (rejeitado:
  teste não determinístico e acoplado a ambiente).

## D10 — Persistência da URL de destino

- **Decision**: coluna `text` com validação de comprimento ≤ 2048 caracteres no serviço
  de aplicação (antes de persistir); sem constraint de tamanho no banco além do tipo.
- **Rationale**: a regra de 2048 é de negócio (FR-011) e deve produzir 400 com mensagem
  clara em português — validar no serviço dá esse controle; o PostgreSQL aceita `text`
  sem limite e não precisa impor outro.
- **Alternatives considered**: `varchar(2048)` (rejeitado: erro de banco não vira
  ProblemDetails amigável; a regra já está no serviço).
