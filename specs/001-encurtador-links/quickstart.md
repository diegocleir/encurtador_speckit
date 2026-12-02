# Quickstart: Encurtador de Links

Guia de validação ponta a ponta da feature. Detalhes de entidades em
[data-model.md](data-model.md) e de request/response em [contracts/](contracts/).

## Pré-requisitos

- .NET 10 SDK
- Docker (PostgreSQL local e Testcontainers)
- `curl`

## Subir o ambiente

```bash
docker run -d --name encurtador-pg -e POSTGRES_PASSWORD=dev -p 5432:5432 postgres:17
```

```bash
dotnet restore
```

```bash
dotnet ef database update --project src/Encurtador.Api
```

Configuração mínima (`appsettings.Development.json`):

```json
{
  "ConnectionStrings": {
    "Default": "Host=localhost;Port=5432;Database=encurtador;Username=postgres;Password=dev"
  },
  "BaseUrl": "http://localhost:5000"
}
```

`BaseUrl` é o endereço público usado para montar `shortUrl` e para bloquear
auto-referência (D8).

```bash
dotnet run --project src/Encurtador.Api
```

## Cenários de validação

Base: `BASE=http://localhost:5000`. Cada cenário cobre critérios de aceite da
[spec](spec.md).

### 1. Criar e redirecionar (caminho feliz)

```bash
curl -s -X POST $BASE/links -H 'Content-Type: application/json' \
  -d '{"url":"https://example.com/alguma/pagina/bem/long"}'
```

Esperado: 201 com `code` de 7 caracteres e `accessCount: 0`.

```bash
curl -s -o /dev/null -w "%{http_code} %{redirect_url}\n" $BASE/<code>
```

Esperado: `302 https://example.com/alguma/pagina/bem/long`.

### 2. Contador público

```bash
curl -s $BASE/links/<code>/stats
```

Esperado: 200 com `accessCount` igual ao número de acessos válidos feitos.

### 3. Código personalizado e caso-sensível

```bash
curl -s -X POST $BASE/links -H 'Content-Type: application/json' \
  -d '{"url":"https://example.com/a","code":"Promo"}'
curl -s -X POST $BASE/links -H 'Content-Type: application/json' \
  -d '{"url":"https://example.com/b","code":"promo"}'
```

Esperado: ambos 201, códigos coexistindo. Repetir com `"code":"Promo"` → 409 com
explicação em português.

### 4. Mesma URL, dois links

Criar duas vezes sem `code` com a mesma `url` → dois 201 com códigos distintos e
contadores independentes.

### 5. Validações (400 + ProblemDetails)

```bash
curl -s -X POST $BASE/links -H 'Content-Type: application/json' \
  -d '{"url":"ftp://example.com/x"}'
```

Esperado: 400 ProblemDetails com mensagem em português. Repetir para: URL > 2048 chars,
URL no host `localhost:5000` (auto-referência), `expiresAt` no passado, `code` com 3
caracteres.

### 6. Expiração

Criar com `expiresAt` daqui a ~60 segundos; acessar antes → 302; aguardar e acessar
depois → 410 com mensagem "Este link expirou..." e contador inalterado em
`/links/<code>/stats` (`expired: true`).

### 7. Código inexistente

```bash
curl -s $BASE/naoexiste123
```

Esperado: 404 com mensagem de link inexistente, distinta da mensagem de expirado.

### 8. Sobrevivência a reinício (FR-008/RF-8)

Criar um link, `Ctrl+C` na aplicação, `dotnet run` novamente e acessar o link → 302
normal e contador continuando de onde parou.

## Rodar os testes

```bash
dotnet test
```

Unitários rodam sem Docker; integração sobe PostgreSQL via Testcontainers
(ver research.md D9).
