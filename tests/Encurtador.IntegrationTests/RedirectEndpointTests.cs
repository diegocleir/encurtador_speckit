using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

namespace Encurtador.IntegrationTests;

[Collection("api")]
public sealed class RedirectEndpointTests(ApiFixture fixture)
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);

    private sealed record StatsResponse(
        string Code,
        string Url,
        long AccessCount,
        DateTimeOffset? ExpiresAt,
        bool Expired);

    private async Task<string> CreateLink(string payload)
    {
        using var raw = new StringContent(payload, System.Text.Encoding.UTF8, "application/json");
        using var client = fixture.Factory.NewClient();
        using var response = await client.PostAsync("/links", raw);
        response.EnsureSuccessStatusCode();
        var body = await response.Content.ReadAsStringAsync();
        return JsonDocument.Parse(body).RootElement.GetProperty("code").GetString()!;
    }

    private async Task<HttpResponseMessage> GetAsync(string path)
    {
        using var client = fixture.Factory.NewClient(followRedirects: false);
        return await client.GetAsync(path);
    }

    [Fact]
    public async Task Redirect_ExistingLink_Returns302ToExactDestination()
    {
        var code = await CreateLink("""{"url":"https://example.com/destino-exato"}""");

        var response = await GetAsync($"/{code}");

        Assert.Equal(HttpStatusCode.Found, response.StatusCode);
        Assert.Equal("https://example.com/destino-exato", response.Headers.Location!.ToString());
        Assert.True(response.Headers.CacheControl!.NoStore);
    }

    [Fact]
    public async Task Redirect_EveryAccessCounts_IncludingRepeats()
    {
        var code = await CreateLink("""{"url":"https://example.com/contador"}""");

        await GetAsync($"/{code}");
        await GetAsync($"/{code}");
        await GetAsync($"/{code}");

        var stats = await StatsOfAsync(code);
        Assert.Equal(3, stats.AccessCount);
    }

    [Fact]
    public async Task Redirect_CodesAreCaseSensitive()
    {
        var code = await CreateLink("""{"url":"https://example.com/mai-min","code":"CasoInt"}""");

        Assert.Equal(HttpStatusCode.NotFound, (await GetAsync($"/{code.ToLowerInvariant()}")).StatusCode);
        Assert.Equal(HttpStatusCode.Found, (await GetAsync($"/{code}")).StatusCode);
    }

    [Fact]
    public async Task Redirect_UnknownCode_Returns404ReadableMessage()
    {
        var response = await GetAsync("/codenotfound123");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        var body = await response.Content.ReadAsStringAsync();
        Assert.Contains("não existe", body);
    }

    [Fact]
    public async Task Redirect_ExpiredLink_Returns410WithDistinctMessageAndNoCount()
    {
        var expiresAt = fixture.Time.UtcNow.AddSeconds(1);
        var code = await CreateLink($$"""{"url":"https://example.com/expira","expiresAt":"{{expiresAt:O}}"}""");
        var before = await StatsOfAsync(code);

        try
        {
            fixture.Time.UtcNow = expiresAt; // fronteira: expira no instante indicado
            var response = await GetAsync($"/{code}");
            var after = await StatsOfAsync(code);

            Assert.Equal(HttpStatusCode.Gone, response.StatusCode);
            var body = await response.Content.ReadAsStringAsync();
            Assert.Contains("expirou", body);
            Assert.Equal(before.AccessCount, after.AccessCount);
        }
        finally
        {
            fixture.Time.UtcNow = DateTimeOffset.UtcNow; // restaura o relógio para os demais testes
        }
    }

    [Fact]
    public async Task Redirect_AfterApplicationRestart_LinkKeepsWorking()
    {
        var code = await CreateLink("""{"url":"https://example.com/sobrevive"}""");

        // Simula reinício: nova instância da aplicação sobre o mesmo PostgreSQL.
        using var restarted = new EncurtadorApiFactory(fixture.ConnectionString, fixture.Time);
        using var restartClient = restarted.NewClient();

        using var response = await restartClient.GetAsync($"/{code}");

        Assert.Equal(HttpStatusCode.Found, response.StatusCode);
        Assert.Equal("https://example.com/sobrevive", response.Headers.Location!.ToString());
        var stats = await StatsOfAsync(code);
        Assert.Equal(1, stats.AccessCount);
    }

    private async Task<StatsResponse> StatsOfAsync(string code)
    {
        using var client = fixture.Factory.NewClient();
        using var response = await client.GetAsync($"/links/{code}/stats");
        response.EnsureSuccessStatusCode();
        return (await response.Content.ReadFromJsonAsync<StatsResponse>(
            Json))!;
    }
}
