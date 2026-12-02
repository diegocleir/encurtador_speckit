using Encurtador.Api.Application;
using Encurtador.Api.Domain;
using Encurtador.UnitTests.Fakes;

namespace Encurtador.UnitTests;

public class LinkServiceCreateTests
{
    private static CreateLinkInput Request(string url) => new(url, Code: null, ExpiresAt: null);

    [Fact]
    public async Task CreateAsync_EveryRequest_GeneratesNewLinkWithOwnCounter()
    {
        var service = TestServices.Create();
        const string url = "https://example.com/pagina";

        var first = await service.CreateAsync(Request(url), CancellationToken.None);
        var second = await service.CreateAsync(Request(url), CancellationToken.None);

        Assert.NotEqual(first.Code, second.Code);
        Assert.Equal(0, first.AccessCount);
        Assert.Equal(0, second.AccessCount);
    }

    [Fact]
    public async Task CreateAsync_WithoutCode_Generates7AlphanumericCharacters()
    {
        var service = TestServices.Create();

        var created = await service.CreateAsync(Request("https://example.com"), CancellationToken.None);

        Assert.Equal(7, created.Code.Length);
        Assert.All(created.Code, character => Assert.True(char.IsAsciiLetterOrDigit(character)));
    }

    [Fact]
    public async Task CreateAsync_WhenGeneratedCodeCollides_RetriesWithNewCode()
    {
        var store = new FakeLinkStore();
        await store.AddAsync(
            new ShortLink("COLLIDE", "https://example.com/antigo", TestServices.Now, null),
            CancellationToken.None);
        var attempts = new Queue<string>(["COLLIDE", "COLLIDE", "OKGOOD7"]);
        var service = TestServices.Create(store, generateCode: attempts.Dequeue);

        var created = await service.CreateAsync(Request("https://example.com"), CancellationToken.None);

        Assert.Equal("OKGOOD7", created.Code);
        Assert.Empty(attempts); // duas colisões, sucesso na terceira tentativa
    }

    [Fact]
    public async Task CreateAsync_WhenCollisionsExceedRetryLimit_PropagatesConflict()
    {
        var store = new FakeLinkStore();
        await store.AddAsync(
            new ShortLink("COLLIDE", "https://example.com/antigo", TestServices.Now, null),
            CancellationToken.None);
        var service = TestServices.Create(store, generateCode: () => "COLLIDE");

        await Assert.ThrowsAsync<CodeInUseException>(
            () => service.CreateAsync(Request("https://example.com"), CancellationToken.None));
    }

    [Fact]
    public async Task CreateAsync_InvalidUrl_IsRejectedWithPortugueseMessage()
    {
        var service = TestServices.Create();

        var exception = await Assert.ThrowsAsync<LinkValidationException>(
            () => service.CreateAsync(Request("ftp://example.com/x"), CancellationToken.None));

        Assert.Equal("A URL de destino deve usar http ou https.", exception.Message);
    }

    [Fact]
    public async Task CreateAsync_UrlPointingToShortener_IsRejected()
    {
        var service = TestServices.Create();

        var exception = await Assert.ThrowsAsync<LinkValidationException>(
            () => service.CreateAsync(Request("http://localhost:5000/qualquer"), CancellationToken.None));

        Assert.Equal("A URL de destino não pode apontar para o próprio encurtador.", exception.Message);
    }
}
