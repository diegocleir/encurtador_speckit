namespace Encurtador.Api.Application;

public sealed class ShortenerOptions
{
    public const string SectionName = "Shortener";

    // Endereço público do encurtador: monta shortUrl e bloqueia auto-referência (RN-5).
    public string BaseUrl { get; set; } = "http://localhost:5000";
}
