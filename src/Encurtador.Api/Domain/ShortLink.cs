namespace Encurtador.Api.Domain;

public sealed class ShortLink
{
    private ShortLink()
    {
        // Reservado para o EF Core.
    }

    public ShortLink(string code, string destinationUrl, DateTimeOffset createdAt, DateTimeOffset? expiresAt)
    {
        Code = code;
        DestinationUrl = destinationUrl;
        CreatedAt = createdAt;
        ExpiresAt = expiresAt;
        AccessCount = 0;
    }

    public string Code { get; } = string.Empty;

    public string DestinationUrl { get; } = string.Empty;

    // RN-4: nunca diminui — o único caminho de mudança é o incremento.
    public long AccessCount { get; private set; }

    public DateTimeOffset? ExpiresAt { get; }

    public DateTimeOffset CreatedAt { get; }

    public bool IsExpired(DateTimeOffset now) => ExpiresAt.HasValue && ExpiresAt.Value <= now;

    public void RegisterAccess() => AccessCount++;
}
