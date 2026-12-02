# Tasks: Encurtador de Links

**Input**: Design documents from `/specs/001-encurtador-links/`

**Prerequisites**: plan.md (required), spec.md (required for user stories), research.md, data-model.md, contracts/

**Tests**: Testes SÃO obrigatórios nesta feature — a constituição (Princípio III) exige
teste unitário para toda regra de negócio e teste de integração de caminho feliz para
todo endpoint.

**Organization**: Tasks are grouped by user story to enable independent implementation and testing of each story.

## Format: `[ID] [P?] [Story] Description`

- **[P]**: Can run in parallel (different files, no dependencies)
- **[Story]**: Which user story this task belongs to (e.g., US1, US2, US3, US4)
- Include exact file paths in descriptions

## Path Conventions

- Projeto único: `src/Encurtador.Api/` e `tests/` na raiz do repositório (ver plan.md)
- Mensagens de erro em português; classes e arquivos em inglês (constituição, Princípio V)
- Commits: `tipo(escopo): descrição (RF-x/RN-x)`

## Phase 1: Setup (Shared Infrastructure)

**Purpose**: Project initialization and basic structure

- [ ] T001 Inicializar repositório git com `.gitignore` para .NET na raiz do projeto
- [ ] T002 Criar `Encurtador.sln` com projetos `src/Encurtador.Api/Encurtador.Api.csproj`, `tests/Encurtador.UnitTests/Encurtador.UnitTests.csproj` e `tests/Encurtador.IntegrationTests/Encurtador.IntegrationTests.csproj` (net10.0)
- [ ] T003 Adicionar `Npgsql.EntityFrameworkCore.PostgreSQL` ao projeto API (justificativa no plan.md)
- [ ] T004 [P] Adicionar `xunit`, `xunit.runner.visualstudio` e `Microsoft.NET.Test.Sdk` aos dois projetos de teste, e `Microsoft.AspNetCore.Mvc.Testing` + `Testcontainers.PostgreSql` ao de integração (justificativas no plan.md)
- [ ] T005 [P] Criar `src/Encurtador.Api/appsettings.json` com `ConnectionStrings:Default` e propriedade `BaseUrl` (endereço público do encurtador, research.md D8)

---

## Phase 2: Foundational (Blocking Prerequisites)

**Purpose**: Core infrastructure that MUST be complete before ANY user story can be implemented

**⚠️ CRITICAL**: No user story work can begin until this phase is complete

- [ ] T006 [P] Criar entidade de domínio em `src/Encurtador.Api/Domain/ShortLink.cs` com todos os campos canônicos: `ShortLink.Code` (PK, caso-sensível, imutável), `ShortLink.DestinationUrl` (≤2048, http/https, nunca auto-referente), `ShortLink.AccessCount` (nunca diminui), `ShortLink.ExpiresAt` (opcional, UTC), `ShortLink.CreatedAt` (UTC) — conforme data-model.md
- [ ] T007 [P] Criar gerador de código em `src/Encurtador.Api/Domain/CodeGenerator.cs`: 7 caracteres de `[A-Za-z0-9]` com `RandomNumberGenerator` (research.md D5), com testes unitários em `tests/Encurtador.UnitTests/CodeGeneratorTests.cs` (comprimento, alfabeto, não-previsibilidade estatística básica)
- [ ] T008 Criar `src/Encurtador.Api/Infrastructure/ShortLinkConfiguration.cs` (fluent: `Code` como PK/UNIQUE caso-sensível, `timestamptz` para datas) e `src/Encurtador.Api/Infrastructure/AppDbContext.cs` — conforme data-model.md (seção "Nota de mapeamento EF Core")
- [ ] T009 Criar migração inicial EF Core (`InitialCreate`) em `src/Encurtador.Api/Infrastructure/Migrations/`
- [ ] T010 Configurar `src/Encurtador.Api/Program.cs`: composition root com DI (DbContext, serviços), ProblemDetails habilitado, binding de `BaseUrl`
- [ ] T011 Criar fixture de integração em `tests/Encurtador.IntegrationTests/PostgresFixture.cs` (Testcontainers, um container por suíte, research.md D9) e `EncurtadorApiFactory.cs` (WebApplicationFactory apontando para o container)

**Checkpoint**: Foundation ready - user story implementation can now begin in parallel

---

## Phase 3: User Story 1 - Encurtar URL e redirecionar visitante (Priority: P1) 🎯 MVP

**Goal**: Criar link curto com código automático e redirecionar visitante ao destino
contando o acesso; código inexistente informa link inexistente.

**Independent Test**: POST /links com URL válida → abrir o link curto → 302 ao destino e
contador incrementado; GET de código inexistente → 404 legível em português.

### Tests for User Story 1

> **NOTE: Write these tests FIRST, ensure they FAIL before implementation**

- [ ] T012 [P] [US1] Testes unitários de validação de URL de destino em `tests/Encurtador.UnitTests/DestinationUrlValidationTests.cs`: esquema http/https, limite canônico de `ShortLink.DestinationUrl` (data-model.md), bloqueio de auto-referência por host configurado (research.md D8)
- [ ] T013 [P] [US1] Testes unitários do serviço de criação em `tests/Encurtador.UnitTests/LinkServiceCreateTests.cs`: todo pedido gera link novo com contador próprio (FR-001), código automático usa `CodeGenerator` (7 chars, data-model.md `ShortLink.Code`), retry em colisão de unicidade (research.md D5), `ShortLink.AccessCount` inicia em 0
- [ ] T014 [P] [US1] Teste de integração do caminho feliz de `POST /links` em `tests/Encurtador.IntegrationTests/CreateLinkEndpointTests.cs` conforme contracts/create-link.md (201, corpo com `shortUrl`, `accessCount: 0`; 400 ProblemDetails em português para URL ftp)
- [ ] T015 [P] [US1] Teste de integração do caminho feliz de `GET /{code}` em `tests/Encurtador.IntegrationTests/RedirectEndpointTests.cs` conforme contracts/redirect.md (302 com `Location` exato; contador +1 por acesso; código inexistente → 404 com mensagem de link inexistente)

### Implementation for User Story 1

- [ ] T016 [US1] Implementar `CreateAsync` em `src/Encurtador.Api/Application/LinkService.cs`: valida `DestinationUrl` (regras canônicas de data-model.md), gera código via `CodeGenerator` com retry sobre violação de UNIQUE (D5), persiste com `CreatedAt` UTC (data-model.md `ShortLink.CreatedAt`); erros de validação lançam exceção de domínio que vira 400 ProblemDetails em português (D3)
- [ ] T017 [US1] Implementar `ResolveForRedirectAsync` em `src/Encurtador.Api/Application/LinkService.cs`: leitura `AsNoTracking` por `Code` (caso-sensível, data-model.md `ShortLink.Code`), incremento atômico de `ShortLink.AccessCount` via `ExecuteUpdateAsync` (research.md D4)
- [ ] T018 [US1] Criar endpoint `POST /links` em `src/Encurtador.Api/Endpoints/LinkEndpoints.cs`: parse do body, delega ao serviço, monta `shortUrl` com `BaseUrl`, retorna 201 conforme contracts/create-link.md (sem lógica de negócio no endpoint — constituição I)
- [ ] T019 [US1] Criar endpoint `GET /{code}` em `src/Encurtador.Api/Endpoints/RedirectEndpoints.cs`: 302 com `Cache-Control: no-store` (contracts/redirect.md); código inexistente → 404 com página/texto legível "Este link não existe ou foi digitado incorretamente." (research.md D2)

**Checkpoint**: At this point, User Story 1 should be fully functional and testable independently — MVP entregável

---

## Phase 4: User Story 2 - Escolher código personalizado (Priority: P2)

**Goal**: Criador informa código próprio (4–20 alfanuméricos, caso-sensível); duplicado
é recusado com explicação.

**Independent Test**: Criar com código próprio válido → link usa exatamente esse código;
repetir o código → 409 com explicação; `Promo` e `promo` coexistem.

### Tests for User Story 2

- [ ] T020 [P] [US2] Testes unitários de validação de código personalizado em `tests/Encurtador.UnitTests/CustomCodeValidationTests.cs`: formato 4–20 `[A-Za-z0-9]` (regra canônica de data-model.md `ShortLink.Code`), caso-sensível na comparação, unicidade inclui códigos de qualquer link existente (RN-1)
- [ ] T021 [P] [US2] Testes de integração em `tests/Encurtador.IntegrationTests/CreateLinkEndpointTests.cs`: código válido → 201 com código exato; formato inválido → 400 ProblemDetails; código duplicado → 409 ProblemDetails explicando o motivo; `Promo`+`promo` coexistem (contracts/create-link.md)

### Implementation for User Story 2

- [ ] T022 [US2] Estender `CreateAsync` em `src/Encurtador.Api/Application/LinkService.cs`: aceitar `code` opcional, validar formato canônico de `ShortLink.Code` (data-model.md), tratar violação de UNIQUE como conflito de código (exceção de domínio → 409 com mensagem em português, research.md D3)
- [ ] T023 [US2] Mapear exceção de código-duplicado para 409 ProblemDetails com explicação do motivo em `src/Encurtador.Api/Program.cs` (ou middleware de erros) conforme contracts/create-link.md

**Checkpoint**: At this point, User Stories 1 AND 2 should both work independently

---

## Phase 5: User Story 3 - Acompanhar total de acessos (Priority: P2)

**Goal**: Qualquer pessoa que conhece o código consulta o total de acessos do link.

**Independent Test**: Criar link, acessar N vezes, consultar stats → retorna exatamente N
(nunca diminui).

### Tests for User Story 3

- [ ] T024 [P] [US3] Teste unitário em `tests/Encurtador.UnitTests/LinkServiceStatsTests.cs`: stats reflete exatamente os incrementos de `ShortLink.AccessCount` (data-model.md), inclui link sem acessos (0), código inexistente → erro de domínio
- [ ] T025 [P] [US3] Teste de integração do caminho feliz de `GET /links/{code}/stats` em `tests/Encurtador.IntegrationTests/StatsEndpointTests.cs` conforme contracts/get-stats.md (200 com `accessCount` exato após N acessos; 404 ProblemDetails para código inexistente; `promo` vs `Promo` distintos)

### Implementation for User Story 3

- [ ] T026 [US3] Implementar `GetStatsAsync` em `src/Encurtador.Api/Application/LinkService.cs`: leitura `AsNoTracking` por `Code`, projeta resposta do contrato (`code`, `url`, `ShortLink.AccessCount`, `expiresAt`, `expired` sempre false até US4), código inexistente → exceção de não-encontrado
- [ ] T027 [US3] Criar endpoint `GET /links/{code}/stats` em `src/Encurtador.Api/Endpoints/LinkEndpoints.cs`: 200 conforme contracts/get-stats.md; não-encontrado → 404 ProblemDetails em português (delega ao middleware de erros)

**Checkpoint**: At this point, User Stories 1, 2 AND 3 should all work independently

---

## Phase 6: User Story 4 - Definir expiração para o link (Priority: P3)

**Goal**: Expiração opcional em UTC; link expirado não redireciona, não conta acesso e
responde mensagem própria; código de link expirado não pode ser reutilizado.

**Independent Test**: Link com expiração futura → redirect normal; após o instante → 410
com mensagem de expirado e contador inalterado; criar com expiração no passado → 400.

### Tests for User Story 4

- [ ] T028 [P] [US4] Testes unitários de expiração em `tests/Encurtador.UnitTests/ExpirationTests.cs`: `expiresAt` no passado recusado na criação (regra canônica de `ShortLink.ExpiresAt` em data-model.md), fronteira `<=` — no instante exato já expira (research.md D7), expirado não redireciona nem incrementa `ShortLink.AccessCount` (RN-3), código de expirado segue indisponível (RN-1)
- [ ] T029 [P] [US4] Testes de integração em `tests/Encurtador.IntegrationTests/RedirectEndpointTests.cs` e `CreateLinkEndpointTests.cs`: acesso pós-expiração → 410 com mensagem distinta da de inexistente e contador inalterado; `expiresAt` no passado → 400; criar reutilizando código de link expirado → 409; stats de expirado → 200 com `expired: true` (contracts/redirect.md, create-link.md, get-stats.md)

### Implementation for User Story 4

- [ ] T030 [US4] Estender `CreateAsync` em `src/Encurtador.Api/Application/LinkService.cs`: aceitar `expiresAt`, validar futuro em UTC (data-model.md `ShortLink.ExpiresAt`), erro de validação → 400 ProblemDetails em português
- [ ] T031 [US4] Estender `ResolveForRedirectAsync` em `src/Encurtador.Api/Application/LinkService.cs`: expirado (`ExpiresAt <= agora`, research.md D7) → resultado de expirado sem incremento; endpoint de redirect responde 410 com "Este link expirou e não está mais disponível." (research.md D2) em `src/Encurtador.Api/Endpoints/RedirectEndpoints.cs`
- [ ] T032 [US4] Ajustar `GetStatsAsync` em `src/Encurtador.Api/Application/LinkService.cs`: `expired` derivado de `ExpiresAt <= agora`; link expirado continua 200 com contador preservado (contracts/get-stats.md)

**Checkpoint**: All user stories should now be independently functional

---

## Phase 7: Polish & Cross-Cutting Concerns

**Purpose**: Improvements that affect multiple user stories

- [ ] T033 Executar todos os cenários de quickstart.md manualmente e registrar resultados (inclui reinício da aplicação para FR-009)
- [ ] T034 [P] Revisão de conformidade com a constituição: mensagens de erro em português, classes/arquivos em inglês, nenhuma regra de negócio em endpoint, toda dependência com justificativa no plan.md
- [ ] T035 [P] Ajustes de robustez: limite de tentativas de retry na geração de código (research.md D5) e resposta de erro consistente para payload malformado de `POST /links` (400 ProblemDetails)
- [ ] T036 Rodar `dotnet test` completo (unit + integração) e `dotnet ef migrations has-pending-model-changes` para garantir build verde e modelo íntegro

---

## Dependencies & Execution Order

### Phase Dependencies

- **Setup (Phase 1)**: No dependencies - can start immediately
- **Foundational (Phase 2)**: Depends on Setup completion - BLOCKS all user stories
- **User Stories (Phase 3+)**: All depend on Foundational phase completion
  - Ordem recomendada: P1 → P2 → P3 (US2 e US3 podem rodar em paralelo após US1)
- **Polish (Phase 7)**: Depends on all desired user stories being complete

### User Story Dependencies

- **User Story 1 (P1)**: Sem dependência de outras stories — MVP
- **User Story 2 (P2)**: Estende `CreateAsync` de US1 (mesmo método/arquivo), mas testável de forma independente
- **User Story 3 (P2)**: Apenas lê dados produzidos por US1; endpoint próprio
- **User Story 4 (P3)**: Estende criação, redirect e stats já existentes; testável de forma independente

### Within Each User Story

- Tests MUST be written and FAIL before implementation (constituição III)
- Serviço de aplicação antes dos endpoints (constituição I)
- Story complete before moving to next priority

### Parallel Opportunities

- Setup: T004 e T005 em paralelo
- Foundational: T006 e T007 em paralelo (arquivos distintos); T008–T011 em sequência após eles
- Dentro de cada story: todas as tarefas de teste [P] em paralelo
- US2 e US3 em paralelo após US1 (arquivos de teste distintos; cuidado: ambas tocam `LinkService.cs` — se paralelas, combinar ao final)

---

## Parallel Example: User Story 1

```text
# Escrever todos os testes de US1 juntos (antes da implementação):
Task: "Testes unitários de validação de URL em tests/Encurtador.UnitTests/DestinationUrlValidationTests.cs"
Task: "Testes unitários de criação em tests/Encurtador.UnitTests/LinkServiceCreateTests.cs"
Task: "Integração POST /links em tests/Encurtador.IntegrationTests/CreateLinkEndpointTests.cs"
Task: "Integração GET /{code} em tests/Encurtador.IntegrationTests/RedirectEndpointTests.cs"
```

---

## Implementation Strategy

### MVP First (User Story 1 Only)

1. Complete Phase 1: Setup
2. Complete Phase 2: Foundational (CRITICAL - blocks all stories)
3. Complete Phase 3: User Story 1 (tests que falham → implementação → verdes)
4. **STOP and VALIDATE**: quickstart.md cenários 1 e 7
5. Deploy/demo se pronto

### Incremental Delivery

1. Setup + Foundational → fundação pronta
2. US1 → criar/redirect/contagem funcionando → MVP
3. US2 → código personalizado + 409 → demonstrável
4. US3 → stats público → demonstrável
5. US4 → expiração + 410 → feature completa
6. Polish → quickstart completo verde

---

## Notes

- [P] tasks = different files, no dependencies
- [Story] label maps task to specific user story for traceability
- Each user story should be independently completable and testable
- Verify tests fail before implementing
- Commit after each task or logical group no formato `tipo(escopo): descrição (RF-x/RN-x)`
- Stop at any checkpoint to validate story independently
- Decisões de design citadas (D1–D10) vivem em research.md; não replique prose nos tasks
