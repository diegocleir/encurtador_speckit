namespace Encurtador.Api.Application;

public sealed record CreateLinkInput(string? Url, string? Code, DateTimeOffset? ExpiresAt);

public sealed record CreatedLink(
    string Code,
    string DestinationUrl,
    long AccessCount,
    DateTimeOffset? ExpiresAt,
    DateTimeOffset CreatedAt);

public sealed record LinkStats(
    string Code,
    string Url,
    long AccessCount,
    DateTimeOffset? ExpiresAt,
    bool Expired);

public enum RedirectStatus
{
    Found,
    NotFound,
    Expired,
}

public sealed record RedirectResolution(RedirectStatus Status, string? DestinationUrl)
{
    public static RedirectResolution FoundAt(string destinationUrl) =>
        new(RedirectStatus.Found, destinationUrl);

    public static readonly RedirectResolution NotFound = new(RedirectStatus.NotFound, null);

    public static readonly RedirectResolution Expired = new(RedirectStatus.Expired, null);
}
