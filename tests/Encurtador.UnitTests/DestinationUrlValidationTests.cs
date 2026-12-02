using Encurtador.Api.Domain;

namespace Encurtador.UnitTests;

public class DestinationUrlValidationTests
{
    private const string BaseUrl = "http://localhost:5000";

    [Theory]
    [InlineData("http://example.com/pagina")]
    [InlineData("https://example.com/pagina?a=1&b=2")]
    [InlineData("https://sub.dominio.com.br/caminho/profundo#ancora")]
    public void Validate_HttpOrHttpsUrl_IsAccepted(string url)
    {
        var exception = Record.Exception(() => DestinationUrlRules.Validate(url, BaseUrl));

        Assert.Null(exception);
    }

    [Theory]
    [InlineData("ftp://example.com/arquivo")]
    [InlineData("javascript:alert(1)")]
    [InlineData("example.com/sem-esquema")]
    [InlineData("")]
    [InlineData(null)]
    public void Validate_InvalidSchemeOrMissingUrl_IsRejected(string? url)
    {
        var exception = Assert.Throws<LinkValidationException>(
            () => DestinationUrlRules.Validate(url, BaseUrl));

        Assert.Equal("A URL de destino deve usar http ou https.", exception.Message);
    }

    [Fact]
    public void Validate_UrlWith2048Characters_IsAccepted()
    {
        var url = $"https://example.com/{new string('a', 2048 - "https://example.com/".Length)}";

        var exception = Record.Exception(() => DestinationUrlRules.Validate(url, BaseUrl));

        Assert.Null(exception);
    }

    [Fact]
    public void Validate_UrlWith2049Characters_IsRejected()
    {
        var url = $"https://example.com/{new string('a', 2049 - "https://example.com/".Length)}";

        var exception = Assert.Throws<LinkValidationException>(() => DestinationUrlRules.Validate(url, BaseUrl));

        Assert.Equal("A URL de destino deve ter no máximo 2048 caracteres.", exception.Message);
    }

    [Theory]
    // Host e porta iguais aos da base pública, inclusive com caso diferente no host.
    [InlineData("http://localhost:5000/", "http://localhost:5000")]
    [InlineData("http://LOCALHOST:5000/qualquer-coisa", "http://localhost:5000")]
    // Porta padrão equivale à porta omitida.
    [InlineData("https://encurtador.app:443/x", "https://encurtador.app")]
    public void Validate_UrlPointingToShortenerItself_IsRejected(string url, string baseUrl)
    {
        var exception = Assert.Throws<LinkValidationException>(() => DestinationUrlRules.Validate(url, baseUrl));

        Assert.Equal("A URL de destino não pode apontar para o próprio encurtador.", exception.Message);
    }

    [Theory]
    // Outra porta não é o encurtador.
    [InlineData("http://localhost:5001/x", "http://localhost:5000")]
    [InlineData("http://localhost/x", "http://localhost:5000")]
    // Host parecido mas diferente não deve dar falso positivo.
    [InlineData("https://encurtador.app.evil.com/x", "https://encurtador.app")]
    public void Validate_DifferentHostOrPort_IsAccepted(string url, string baseUrl)
    {
        var exception = Record.Exception(() => DestinationUrlRules.Validate(url, baseUrl));

        Assert.Null(exception);
    }
}
