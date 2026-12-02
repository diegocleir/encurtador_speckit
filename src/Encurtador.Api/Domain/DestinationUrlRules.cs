namespace Encurtador.Api.Domain;

public static class DestinationUrlRules
{
    public const int MaxLength = 2048;

    public static void Validate(string? url, string baseUrl)
    {
        if (url is not null && url.Length > MaxLength)
        {
            throw new LinkValidationException(
                "A URL de destino deve ter no máximo 2048 caracteres.");
        }

        if (string.IsNullOrWhiteSpace(url)
            || !Uri.TryCreate(url, UriKind.Absolute, out var destination)
            || (destination.Scheme != Uri.UriSchemeHttp
                && destination.Scheme != Uri.UriSchemeHttps))
        {
            throw new LinkValidationException(
                "A URL de destino deve usar http ou https.");
        }

        if (Uri.TryCreate(baseUrl, UriKind.Absolute, out var self)
            && string.Equals(destination.Host, self.Host, StringComparison.OrdinalIgnoreCase)
            && EffectivePort(destination) == EffectivePort(self))
        {
            throw new LinkValidationException(
                "A URL de destino não pode apontar para o próprio encurtador.");
        }
    }

    // Porta padrão (80/443) equivale à porta omitida.
    private static int EffectivePort(Uri uri) => uri.IsDefaultPort ? -1 : uri.Port;
}
