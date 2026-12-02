<!--
Sync Impact Report
- Version change: (documento inicial, template virgem) → 1.0.0
- Modified principles: nenhum (adoção inicial)
- Added sections: Core Principles (I–V), Technology Stack, Convenções, Governance
- Removed sections: nenhuma
- Follow-up TODOs: nenhum
-->

# Encurtador Constitution

## Core Principles

### I. Arquitetura em Camadas

Endpoints NUNCA acessam o banco de dados diretamente: todo acesso passa por um serviço de
aplicação. Regras de negócio NÃO vivem em endpoints nem em handlers HTTP; elas pertencem a
serviços de aplicação ou ao domínio. Endpoints são responsáveis apenas por I/O HTTP:
parse de requisição, delegação e resposta.

**Rationale**: separar transporte de lógica torna cada regra de negócio testável sem HTTP
e impede que mudanças de contrato contaminem o domínio.

### II. Stack Fixa

O projeto usa .NET 10 com C# e Minimal APIs. A persistência é PostgreSQL via EF Core.
Os testes usam xUnit. Mudanças de stack exigem emenda da constituição (ver Governance),
não apenas decisão no plano.

**Rationale**: uma constituição que permite trocar stack por conveniência deixa de ser
um contrato; a barreira de emenda força discussão explícita.

### III. Qualidade Testável (NON-NEGOTIABLE)

Toda regra de negócio TEM teste unitário. Todo endpoint TEM pelo menos um teste de
integração de caminho feliz. Todo erro de validação retorna HTTP 400 com payload
`ProblemDetails`. Entregas que violam qualquer uma dessas regras estão incompletas.

**Rationale**: critérios objetivos de aceite eliminam o "testo depois" e padronizam o
contrato de erro para consumidores da API.

### IV. Dependências Justificadas

Nenhuma dependência nova entra no projeto sem justificativa escrita no plano de
implementação. A justificativa DEVE declarar o problema resolvido e por que a stack
existente não o resolve.

**Rationale**: cada dependência é custo de manutenção e superfície de risco; o custo de
escrever uma justificativa filtra acréscimos ociosos (YAGNI).

### V. Convenções de Nomenclatura e Idioma

Nomes de classes, arquivos e identificadores de código são em inglês. Mensagens de erro
voltadas ao usuário/consumidor da API são em português. Commits seguem o formato
`tipo(escopo): descrição` e incluem o identificador do requisito que implementam.

**Rationale**: código em inglês facilita colaboração e uso de bibliotecas; erros em
português atendem o público-alvo; commits rastreáveis ligam mudança a requisito.

## Technology Stack

- Runtime e linguagem: .NET 10, C#.
- API: Minimal APIs.
- Persistência: PostgreSQL, acessado exclusivamente via EF Core.
- Testes: xUnit (unitários e de integração).

## Development Workflow

- Planejamento segue o fluxo Spec Kit: especificação → plano → tarefas → implementação.
- O plano de implementação registra toda dependência nova proposta, com sua justificativa.
- Todo commit identifica o requisito que atende: `tipo(escopo): descrição (ID-do-requisito)`.

## Governance

Esta constituição prevalece sobre qualquer plano, especificação ou prática.

- Se um plano ou especificação contradisser a constituição, quem muda é o plano.
- Emendas à constituição acontecem apenas em commit dedicado, sem outras mudanças misturadas.
- O versionamento segue versionamento semântico: MAJOR para remoção/redefinição de princípios
  incompatíveis, MINOR para princípios ou seções novos ou expandidos, PATCH para esclarecimentos
  e correções de texto.
- Toda revisão de plano e de código verifica conformidade com os princípios acima; violações
  detectadas bloqueiam a entrega.

**Version**: 1.0.0 | **Ratified**: 2026-12-02 | **Last Amended**: 2026-12-02
