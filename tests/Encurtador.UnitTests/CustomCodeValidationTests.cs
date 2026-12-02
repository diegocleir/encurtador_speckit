using Encurtador.Api.Application;
using Encurtador.Api.Domain;
using Encurtador.UnitTests.Fakes;

namespace Encurtador.UnitTests;

public class CustomCodeValidationTests
{
    [Theory]
    [InlineData("abcd")]
    [InlineData("Promo2026")]
    [InlineData("12345678901234567890")] // 20 caracteres: limite máximo
    [InlineData("ABCdef9")]
    public void CodeRules_ValidCodes_AreAccepted(string code)
    {
        Assert.True(CodeRules.IsValid(code));
    }

    [Theory]
    [InlineData("abc")]                       // 3 caracteres: abaixo do mínimo
    [InlineData("123456789012345678901")]     // 21 caracteres: acima do máximo
    [InlineData("Promo!")]
    [InlineData("cod-igo")]
    [InlineData("com espa")]
    [InlineData("")]
    public void CodeRules_InvalidCodes_AreRejected(string code)
    {
        Assert.False(CodeRules.IsValid(code));
    }

    private static CreateLinkInput RequestWithCode(string code) =>
        new("https://example.com/pagina", code, ExpiresAt: null);

    [Fact]
    public async Task CreateAsync_ValidCustomCode_CreatesLinkWithExactCode()
    {
        var service = TestServices.Create();

        var created = await service.CreateAsync(RequestWithCode("Promo2026"), CancellationToken.None);

        Assert.Equal("Promo2026", created.Code);
    }

    [Fact]
    public async Task CreateAsync_InvalidCustomCode_IsRejectedWithPortugueseMessage()
    {
        var service = TestServices.Create();

        var exception = await Assert.ThrowsAsync<LinkValidationException>(
            () => service.CreateAsync(RequestWithCode("ab"), CancellationToken.None));

        Assert.Equal("O código deve ter entre 4 e 20 caracteres e conter apenas letras e números.", exception.Message);
    }

    [Fact]
    public async Task CreateAsync_CustomCodeAlreadyInUse_IsRejectedAsConflict()
    {
        var service = TestServices.Create();
        await service.CreateAsync(RequestWithCode("Promo2026"), CancellationToken.None);

        var exception = await Assert.ThrowsAsync<CodeInUseException>(
            () => service.CreateAsync(RequestWithCode("Promo2026"), CancellationToken.None));

        Assert.Equal("O código 'Promo2026' já está em uso por outro link.", exception.Message);
    }

    [Fact]
    public async Task CreateAsync_CodesDifferingOnlyByCase_Coexist()
    {
        var service = TestServices.Create();

        var upper = await service.CreateAsync(RequestWithCode("Promo"), CancellationToken.None);
        var lower = await service.CreateAsync(RequestWithCode("promo"), CancellationToken.None);

        Assert.Equal("Promo", upper.Code);
        Assert.Equal("promo", lower.Code);
    }
}
