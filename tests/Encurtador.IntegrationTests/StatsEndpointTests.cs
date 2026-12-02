using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

namespace Encurtador.IntegrationTests;

[Collection("api")]
public sealed class StatsEndpointTests(ApiFixture fixture)
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);

    private sealed record StatsResponse(
        string Code,
        string Url,
        long AccessCount,
        DateTimeOffset? ExpiresAt,
        bool Expired);

    private sealed record Problem(string? Title, int? Status, string? Detail);

    private async Task<string> CreateLink(string payload)
    {
        using var raw = new StringContent(payload, System.Text.Encoding.UTF8, "application/json");
        using var client = fixture.Factory.NewClient();
        using var response = await client.PostAsync("/links", raw);
        response.EnsureSuccessStatusCode();
        var body = await response.Content.ReadAsStringAsync();
        return JsonDocument.Parse(body).RootElement.GetProperty("code").GetString()!;
    }

    private async Task<HttpResponseMessage> RedirectOnceAsync(string code)
    {
        using var client = fixture.Factory.NewClient(followRedirects: false);
        return await client.GetAsync($"/{code}");
    }

    [Fact]
    public async Task Stats_NewLinkPublicEndpoint_ReturnsZeroAccesses()
    {
        var code = await CreateLink("""{"url":"https://example.com/stats-zero"}""");

        using var client = fixture.Factory.NewClient();
        using var response = await client.GetAsync($"/links/{code}/stats");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var stats = await response.Content.ReadFromJsonAsync<StatsResponse>(Json);
        Assert.Equal(0, stats!.AccessCount);
        Assert.Equal("https://example.com/stats-zero", stats.Url);
        Assert.False(stats.Expired);
        Assert.Null(stats.ExpiresAt);
    }

    [Fact]
    public async Task Stats_AfterAccesses_ReturnsExactValidatedTotal()
    {
        var code = await CreateLink("""{"url":"https://example.com/stats-contagem"}""");

        await RedirectOnceAsync(code);
        await RedirectOnceAsync(code);

        using var client = fixture.Factory.NewClient();
        using var response = await client.GetAsync($"/links/{code}/stats");
        var stats = await response.Content.ReadFromJsonAsync<StatsResponse>(Json);
        Assert.Equal(2, stats!.AccessCount);
    }

    [Fact]
    public async Task Stats_ExpiredAccessAttempts_DoNotCount()
    {
        var expiresAt = fixture.Time.UtcNow.AddSeconds(1);
        var code = await CreateLink($$"""{"url":"https://example.com/stats-expira","expiresAt":"{{expiresAt:O}}"}""");
        await RedirectOnceAsync(code); // acesso válido antes da expiração

        try
        {
            fixture.Time.UtcNow = expiresAt.AddSeconds(1);
            await RedirectOnceAsync(code); // expirado: não conta

            using var client = fixture.Factory.NewClient();
            using var response = await client.GetAsync($"/links/{code}/stats");
            var stats = await response.Content.ReadFromJsonAsync<StatsResponse>(Json);
            Assert.True(stats!.Expired);
            Assert.Equal(1, stats.AccessCount); // apenas o acesso válido
        }
        finally
        {
            fixture.Time.UtcNow = DateTimeOffset.UtcNow;
        }
    }

    [Fact]
    public async Task Stats_UnknownCode_Returns404ProblemDetails()
    {
        using var client = fixture.Factory.NewClient();
        using var response = await client.GetAsync("/links/codinexist/stats");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType!.MediaType);
        var problem = await response.Content.ReadFromJsonAsync<Problem>(Json);
        Assert.Equal(404, problem!.Status);
        Assert.Contains("codinexist", problem.Detail);
    }

    [Fact]
    public async Task Stats_CodesAreCaseSensitive()
    {
        await CreateLink("""{"url":"https://example.com/stats-caso","code":"StatCaso"}""");

        using var client = fixture.Factory.NewClient();
        using var lower = await client.GetAsync("/links/statcaso/stats");
        using var upper = await client.GetAsync("/links/StatCaso/stats");

        Assert.Equal(HttpStatusCode.NotFound, lower.StatusCode);
        Assert.Equal(HttpStatusCode.OK, upper.StatusCode);
    }
}
