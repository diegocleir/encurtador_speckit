# Implementation Plan: Encurtador de Links

**Branch**: `001-encurtador-links` | **Date**: 2026-12-02 | **Spec**: [spec.md](spec.md)

**Input**: Feature specification from `/specs/001-encurtador-links/spec.md`

**Note**: This template is filled in by the `/speckit-plan` command; its definition describes the execution workflow.

## Summary

Encurtador de links como web service: criação de links com código automático (7
alfanuméricos) ou personalizado (4–20), redirecionamento direto com contagem atômica de
acessos, contador público por código e expiração opcional em UTC. Persistência
PostgreSQL via EF Core garante sobrevivência a reinícios (RF-8) e unicidade caso
sensível de códigos. Endpoints Minimal API finos delegando a serviços de aplicação,
conforme a constituição.

## Technical Context

**Language/Version**: C# / .NET 10

**Primary Dependencies**: ASP.NET Core Minimal APIs, EF Core (provider Npgsql)

**Storage**: PostgreSQL via EF Core

**Testing**: xUnit (unitários e integração)

**Target Platform**: servidor Linux em container (dev em macOS)

**Project Type**: web-service (API HTTP)

**Performance Goals**: redirecionamento < 2s no p95 (SC-002); caminho de redirect magro
(1 leitura + 1 incremento atômico)

**Constraints**: erros de validação → 400 com ProblemDetails (constituição); mensagens
de erro em português; códigos caso-sensíveis; datas sempre em UTC; nenhuma dependência
nova sem justificativa (ver abaixo)

**Scale/Scope**: MVP — 1 entidade, 3 endpoints, 1 serviço de aplicação

### Dependências e justificativas (Princípio IV da constituição)

| Dependência | Justificativa |
|---|---|
| `Npgsql.EntityFrameworkCore.PostgreSQL` | Provider EF Core obrigatório para PostgreSQL (stack fixa da constituição); EF Core não fala PostgreSQL sem provider. |
| `xunit` + `xunit.runner.visualstudio` | Framework de testes fixado pela constituição. |
| `Microsoft.NET.Test.Sdk` | Executor de testes exigido por qualquer projeto xUnit (`dotnet test`). |
| `Microsoft.AspNetCore.Mvc.Testing` | `WebApplicationFactory` para testes de integração de caminho feliz por endpoint (exigidos pela constituição) sem publicar a aplicação. |
| `Testcontainers.PostgreSql` | Sobe PostgreSQL real nos testes de integração. Alternativa (provider InMemory do EF Core) foi rejeitada: não valida constraint única caso-sensível nem SQL de incremento atômico, ambos requisitos centrais (FR-004, FR-006, FR-009). |
| `Microsoft.EntityFrameworkCore.Design` | Companheiro da ferramenta `dotnet-ef`: exigida para criar/aplicar migrações (`InitialCreate`). Sem uso em runtime. |
| `ILinkStore` (abstração, sem pacote) | Separa o `LinkService` do EF Core, permitindo testes unitários rápidos com fake (constituição III) mantendo o EF encapsulado em Infrastructure. |

## Constitution Check

*GATE: Must pass before Phase 0 research. Re-check after Phase 1 design.*

| Portão (Princípio) | Verificação | Status |
|---|---|---|
| I. Arquitetura em Camadas | Endpoints Minimal API só fazem I/O HTTP; toda regra vive em serviços de aplicação/domínio; acesso a banco exclusivamente via serviço de aplicação. | ✅ PASS |
| II. Stack Fixa | .NET 10, C#, Minimal APIs, PostgreSQL via EF Core, xUnit — conforme Technical Context. | ✅ PASS |
| III. Qualidade Testável | Plano inclui testes unitários por regra de negócio, integração de caminho feliz por endpoint e 400+ProblemDetails em validação. | ✅ PASS |
| IV. Dependências Justificadas | Todas as dependências listadas acima com justificativa escrita. | ✅ PASS |
| V. Convenções | Classes/arquivos em inglês; mensagens de erro em português; commits `tipo(escopo): descrição (ID-do-requisito)`. | ✅ PASS |

*Re-check pós-design (Phase 1): mantido — nenhuma decisão de design introduziu violação
(ver artifacts data-model.md, contracts/, quickstart.md).*

## Project Structure

### Documentation (this feature)

```text
specs/001-encurtador-links/
├── plan.md              # This file (/speckit-plan command output)
├── research.md          # Phase 0 output (/speckit-plan command)
├── data-model.md        # Phase 1 output (/speckit-plan command)
├── quickstart.md        # Phase 1 output (/speckit-plan command)
├── contracts/           # Phase 1 output (/speckit-plan command)
│   ├── create-link.md
│   ├── redirect.md
│   └── get-stats.md
└── tasks.md             # Phase 2 output (/speckit-tasks command - NOT created by /speckit-plan)
```

### Source Code (repository root)

```text
Encurtador.sln
src/
└── Encurtador.Api/
    ├── Endpoints/           # Minimal API: só I/O HTTP, delega ao serviço
    ├── Application/         # LinkService: casos de uso (criar, redirecionar, stats)
    ├── Domain/              # ShortLink, regras de validação, geração de código
    ├── Infrastructure/      # AppDbContext (EF Core + Npgsql), migrations
    └── Program.cs           # composition root, Problemdetails, tratamento de erros

tests/
├── Encurtador.UnitTests/        # xUnit: regras de negócio isoladas
└── Encurtador.IntegrationTests/ # xUnit + WebApplicationFactory + Testcontainers (PostgreSQL real)
```

**Structure Decision**: Projeto único de API com separação interna Endpoints/Application/
Domain/Infrastructure — cumpre o Princípio I (camadas) sem multiprematurar em múltiplos
projetos .csproj. Dois projetos de teste separam unitário (rápido, sem I/O) de
integração (sobe PostgreSQL via Testcontainers).

## Complexity Tracking

> **Fill ONLY if Constitution Check has violations that must be justified**

Nenhuma violação — todos os portões da constituição passaram sem exceção.
