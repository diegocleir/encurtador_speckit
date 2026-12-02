# Feature Specification: Encurtador de Links

**Feature Branch**: `001-encurtador-links`

**Created**: 2026-12-02

**Status**: Draft

**Input**: Descrição do usuário: "Encurtador de links: transformar URL longa em link curto compartilhável, medir quantos acessos o link recebeu, com código personalizável e expiração opcional."

## User Scenarios & Testing *(mandatory)*

### User Story 1 - Encurtar URL e redirecionar visitante (Priority: P1)

Uma pessoa tem uma URL longa que quebra em mensagens, e-mails e materiais impressos.
Ela informa a URL de destino ao sistema e recebe de volta um link curto. Quando qualquer
visitante abre esse link curto, é levado diretamente ao destino, sem nenhuma tela
intermediária, e o acesso é registrado no contador daquele link.

**Why this priority**: É a proposta central do produto — sem encurtar e redirecionar, não
existe valor. Forma sozinho um MVP utilizável.

**Independent Test**: Criar um link a partir de uma URL válida, abrir o link curto no
navegador e confirmar o redirecionamento ao destino e o incremento do contador.

**Acceptance Scenarios**:

1. **Given** uma URL válida de destino, **When** o criador solicita um link curto sem
   informar código, **Then** o sistema responde com um link curto cujo código tem 7
   caracteres alfanuméricos gerados automaticamente.
2. **Given** um link curto válido existente, **When** um visitante acessa o link curto,
   **Then** o visitante é redirecionado à URL de destino sem tela intermediária e o
   contador do link é incrementado em 1.
3. **Given** uma URL já encurtada anteriormente, **When** o criador solicita um novo link
   para a mesma URL, **Then** recebe um link novo, com código distinto e contador próprio.
4. **Given** um visitante acessa um código que não existe, **When** a requisição é
   processada, **Then** o sistema informa, em mensagem legível para pessoas, que o link
   não existe.

---

### User Story 2 - Escolher código personalizado (Priority: P2)

O criador quer um código legível e memorável (ex.: `Promo2026`) em vez de um código
aleatório. Ele informa o código desejado na criação; se o código estiver livre e válido,
o link é criado com ele; caso contrário, a criação é recusada com a explicação do motivo.

**Why this priority**: Diferencial de usabilidade (links "faláveis" em rádio, slides,
cartazes), mas o produto já funciona sem ele.

**Independent Test**: Criar um link com código próprio válido e confirmar que o link curto
usa exatamente esse código; tentar criar com código já em uso e confirmar a recusa com
explicação.

**Acceptance Scenarios**:

1. **Given** um código próprio entre 4 e 20 caracteres contendo apenas letras e números,
   ainda não utilizado, **When** o criador cria o link, **Then** o link curto é criado com
   exatamente esse código.
2. **Given** que já existe um link com código `Promo`, **When** se cria um link com código
   `promo`, **Then** ambos os links coexistem como links diferentes (maiúsculas e
   minúsculas distinguem códigos).
3. **Given** um código já em uso por qualquer link, inclusive expirado, **When** o criador
   tenta criar um novo link com esse código, **Then** a criação é recusada com explicação
   de que o código está em uso.
4. **Given** um código fora das regras (menos de 4 ou mais de 20 caracteres, ou com
   caracteres que não são letras nem números), **When** o criador tenta criar o link,
   **Then** a criação é recusada com explicação do formato exigido.

---

### User Story 3 - Acompanhar total de acessos (Priority: P2)

O criador quer medir o alcance do link: ele consulta o total de acessos de um código e vê
o número acumulado de vezes que o link foi aberto, incluindo acessos repetidos.

**Why this priority**: É a segunda metade da motivação original (medir acessos), mas
depende de links já existirem; a contagem já acontece desde o primeiro acesso (P1).

**Independent Test**: Criar um link, acessá-lo um número conhecido de vezes e confirmar
que a consulta retorna exatamente esse total.

**Acceptance Scenarios**:

1. **Given** um link que recebeu N acessos válidos, **When** qualquer pessoa que conhece o
   código consulta o total, **Then** o sistema retorna exatamente N.
2. **Given** um link existente, **When** acessos repetidos vindos da mesma pessoa ocorrem,
   **Then** cada um deles incrementa o contador.
3. **Given** qualquer link, **When** seu contador é consultado em momentos diferentes,
   **Then** o valor nunca diminui.

---

### User Story 4 - Definir expiração para o link (Priority: P3)

O criador pode informar uma data e hora de expiração (em UTC) na criação do link. A partir
do instante indicado, o link deixa de funcionar: não redireciona, não conta acesso e quem
abre o link recebe uma mensagem legível informando que o link expirou.

**Why this priority**: Caso de uso relevante para campanhas temporárias, mas a menor fatia
da funcionalidade; o produto já entrega valor sem expiração.

**Independent Test**: Criar um link com expiração próxima, acessá-lo antes do instante
(redirect normal) e depois do instante (mensagem de expirado, contador inalterado).

**Acceptance Scenarios**:

1. **Given** um link com expiração futura, **When** um visitante o acessa antes do
   instante de expiração, **Then** o redirecionamento ocorre e o contador é incrementado.
2. **Given** um link cuja expiração já passou, **When** um visitante o acessa, **Then** o
   sistema não redireciona, não incrementa o contador e informa, em mensagem legível e
   distinta da de link inexistente, que o link expirou.
3. **Given** uma data e hora de expiração no passado, **When** o criador tenta criar o
   link, **Then** a criação é recusada com explicação.
4. **Given** um link expirado, **When** alguém tenta criar um novo link reutilizando seu
   código, **Then** a criação é recusada, pois códigos nunca são reutilizados.

---

### Edge Cases

- **Código já em uso** (inclusive por link expirado): a criação é recusada e o motivo é
  explicado.
- **Código inexistente no acesso**: o visitante recebe mensagem legível de link
  inexistente.
- **Link expirado no acesso**: o visitante recebe mensagem legível de link expirado,
  diferente da mensagem de link inexistente.
- **URL de destino com mais de 2048 caracteres**: a criação é recusada.
- **URL de destino que aponta para o próprio encurtador**: a criação é recusada.
- **Expiração no passado**: a criação é recusada.
- **Reinício da aplicação**: links criados antes continuam válidos e funcionais.

## Requirements *(mandatory)*

### Functional Requirements

- **FR-001**: O sistema TEM que receber uma URL de destino e devolver um link curto; cada
  pedido gera um link novo, com contador próprio, mesmo que a URL de destino já tenha sido
  encurtada antes.
- **FR-002**: Quando o criador não informa código, o sistema TEM que gerá-lo automaticamente
  com 7 caracteres alfanuméricos.
- **FR-003**: O sistema TEM que aceitar código informado pelo criador entre 4 e 20
  caracteres, contendo apenas letras e números; maiúsculas e minúsculas são distintas
  ("Promo" e "promo" são códigos diferentes).
- **FR-004**: O código do link TEM que ser único em todo o sistema e NUNCA ser reutilizado,
  mesmo após o link que o usava expirar.
- **FR-005**: Acessar um link curto existente e válido TEM que redirecionar o visitante
  para a URL de destino, sem tela intermediária.
- **FR-006**: Cada acesso a um link válido TEM que incrementar o contador daquele link; o
  contador mede o total de acessos (incluindo repetições), não o número de pessoas
  distintas; o contador NUNCA diminui.
- **FR-007**: O criador TEM que poder definir data e hora de expiração em UTC; no instante
  indicado, o link deixa de funcionar: não redireciona e não conta acesso.
- **FR-008**: O total de acessos de um link TEM que ser consultável publicamente por
  qualquer pessoa que conheça o código.
- **FR-009**: Os links TÊM que continuar válidos após reinício da aplicação.
- **FR-010**: A URL de destino SÓ é aceita com os esquemas http ou https.
- **FR-011**: A URL de destino com mais de 2048 caracteres TEM que ser recusada na criação.
- **FR-012**: A URL de destino que aponta para o próprio encurtador TEM que ser recusada
  na criação.
- **FR-013**: Data e hora de expiração no passado TEM que ser recusada na criação.
- **FR-014**: Qualquer recusa de criação TEM que explicar o motivo ao criador.
- **FR-015**: Acesso a código inexistente TEM que ser respondido com mensagem legível de
  link inexistente.
- **FR-016**: Acesso a link expirado TEM que ser respondido com mensagem legível de link
  expirado, distinta da mensagem de link inexistente.

### Key Entities

- **Link Curto**: a unidade central do produto. Identificado por um código único; aponta
  para uma URL de destino; acumula um contador total de acessos que nunca diminui; pode
  ter uma data e hora de expiração opcional. Um link expirado permanece registrado (seu
  código continua indisponível e seu histórico de acessos consultável).

## Success Criteria *(mandatory)*

### Measurable Outcomes

- **SC-001**: O criador obtém um link curto compartilhável em menos de 1 minuto a partir
  da decisão de encurtar uma URL.
- **SC-002**: 95% dos redirecionamentos levam o visitante ao destino em menos de 2
  segundos após o acesso ao link curto.
- **SC-003**: 0 códigos duplicados aceitos: em 100% das tentativas de criação com código
  já usado, o sistema recusa e explica o motivo.
- **SC-004**: O contador de cada link reflete exatamente o total de acessos válidos
  recebidos (0 acessos perdidos ou descontados).
- **SC-005**: 100% dos links válidos antes de um reinício da aplicação continuam
  redirecionando e contando acessos depois do reinício.
- **SC-006**: Visitantes conseguem distinguir, só pela mensagem, se o problema foi link
  inexistente ou link expirado, em 100% dos dois casos.

## Assumptions

- Não há autenticação: qualquer pessoa pode criar, acessar e consultar métricas de links
  (coerente com o fora de escopo "sem cadastro e login").
- O acesso ao link curto acontece por navegador ou qualquer cliente que siga
  redirecionamento HTTP.
- Todo acesso registrado conta, inclusive o automatizado (filtrar bots está fora de
  escopo).
- A identidade do "próprio encurtador" (para bloquear auto-referência) usa o endereço
  público sob o qual o serviço está publicado; links de destino são comparados a esse
  endereço.
- Data e hora de expiração são interpretadas em UTC, como informado pelo criador.

## Out of Scope

- Cadastro e login de usuários.
- Domínio personalizado.
- Relatório com origem geográfica do acesso.
- Edição do destino de um link já criado.
- Contagem de pessoas distintas ou filtragem de acessos automáticos.
