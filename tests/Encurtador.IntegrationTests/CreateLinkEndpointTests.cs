using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace Encurtador.IntegrationTests;

[Collection("api")]
public sealed class CreateLinkEndpointTests(ApiFixture fixture)
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web)
    {
        DefaultIgnoreCondition = JsonIgnoreCondition.Never,
    };

    private sealed record CreateLinkResponse(
        string Code,
        string ShortUrl,
        string Url,
        long AccessCount,
        DateTimeOffset? ExpiresAt);

    private sealed record Problem(string? Title, int? Status, string? Detail);

    private async Task<HttpResponseMessage> CreateAsync(string payload)
    {
        using var raw = new StringContent(payload, System.Text.Encoding.UTF8, "application/json");
        return await Client().PostAsync("/links", raw);
    }

    private HttpClient Client() => fixture.Factory.NewClient();

    [Fact]
    public async Task Create_WithAutoCode_Returns201WithSevenCharacterCode()
    {
        var response = await CreateAsync("""{"url":"https://example.com/happy-path"}""");

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<CreateLinkResponse>(Json);
        Assert.NotNull(body);
        Assert.Equal(7, body!.Code.Length);
        Assert.All(body.Code, character => Assert.True(char.IsAsciiLetterOrDigit(character)));
        Assert.Equal("https://example.com/happy-path", body.Url);
        Assert.Equal(0, body.AccessCount);
        Assert.Equal(EncurtadorApiFactory.BaseUrl.TrimEnd('/') + '/' + body.Code, body.ShortUrl);
    }

    [Fact]
    public async Task Create_WithCustomCode_ReturnsLinkWithExactCode()
    {
        var response = await CreateAsync("""{"url":"https://example.com/custom","code":"PromoTeste"}""");

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<CreateLinkResponse>(Json);
        Assert.Equal("PromoTeste", body!.Code);
    }

    [Fact]
    public async Task Create_SameDestinationTwice_ProducesTwoDistinctLinks()
    {
        var first = await CreateAsync("""{"url":"https://example.com/repetida"}""");
        var second = await CreateAsync("""{"url":"https://example.com/repetida"}""");

        Assert.Equal(HttpStatusCode.Created, first.StatusCode);
        Assert.Equal(HttpStatusCode.Created, second.StatusCode);
        var firstBody = await first.Content.ReadFromJsonAsync<CreateLinkResponse>(Json);
        var secondBody = await second.Content.ReadFromJsonAsync<CreateLinkResponse>(Json);
        Assert.NotEqual(firstBody!.Code, secondBody!.Code);
        Assert.Equal(0, secondBody.AccessCount);
    }

    [Fact]
    public async Task Create_CodesDifferingOnlyByCase_Coexist()
    {
        var upper = await CreateAsync("""{"url":"https://example.com/upper","code":"PromoMa"}""");
        var lower = await CreateAsync("""{"url":"https://example.com/lower","code":"promoma"}""");

        Assert.Equal(HttpStatusCode.Created, upper.StatusCode);
        Assert.Equal(HttpStatusCode.Created, lower.StatusCode);
    }

    [Fact]
    public async Task Create_DuplicateCode_Returns409ProblemDetailsWithExplanation()
    {
        await CreateAsync("""{"url":"https://example.com/primeiro","code":"Duplicado"}""");

        var response = await CreateAsync("""{"url":"https://example.com/outro","code":"Duplicado"}""");

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType!.MediaType);
        var problem = await response.Content.ReadFromJsonAsync<Problem>(Json);
        Assert.Equal(409, problem!.Status);
        Assert.Contains("Duplicado", problem.Detail);
        Assert.Contains("já está em uso", problem.Detail);
    }

    [Theory]
    [InlineData("""{"url":"https://example.com/a","code":"ab"}""", "entre 4 e 20 caracteres")]
    [InlineData("""{"url":"https://example.com/a","code":"123456789012345678901"}""", "entre 4 e 20 caracteres")]
    [InlineData("""{"url":"https://example.com/a","code":"tem tracinho"}""", "entre 4 e 20 caracteres")]
    [InlineData("""{"url":"ftp://example.com/x"}""", "http ou https")]
    [InlineData("""{"url":"example.com/sem-esquema"}""", "http ou https")]
    [InlineData("""{"url":"https://example.com/expira-no-passado","expiresAt":"2020-01-01T00:00:00Z"}""", "no futuro")]
    public async Task Create_InvalidInput_Returns400ProblemDetailsInPortuguese(
        string payload, string expectedInDetail)
    {
        var response = await CreateAsync(payload);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType!.MediaType);
        var problem = await response.Content.ReadFromJsonAsync<Problem>(Json);
        Assert.Equal(400, problem!.Status);
        Assert.Contains(expectedInDetail, problem.Detail);
    }

    [Fact]
    public async Task Create_TooLongUrl_Returns400()
    {
        var url = "https://example.com/" + new string('a', 2049 - "https://example.com/".Length);
        var response = await CreateAsync($$"""{"url":"{{url}}"}""");

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var problem = await response.Content.ReadFromJsonAsync<Problem>(Json);
        Assert.Contains("no máximo 2048 caracteres", problem!.Detail);
    }

    [Fact]
    public async Task Create_SelfReferencingUrl_Returns400()
    {
        var response = await CreateAsync("""{"url":"http://localhost:5000/qualquer"}""");

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var problem = await response.Content.ReadFromJsonAsync<Problem>(Json);
        Assert.Contains("próprio encurtador", problem!.Detail);
    }

    [Fact]
    public async Task Create_MalformedJson_Returns400ProblemDetails()
    {
        using var raw = new StringContent("{url sem aspas", System.Text.Encoding.UTF8, "application/json");
        var response = await Client().PostAsync("/links", raw);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType!.MediaType);
    }
}
