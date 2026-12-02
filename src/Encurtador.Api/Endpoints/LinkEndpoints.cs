using Encurtador.Api.Application;
using Microsoft.Extensions.Options;

namespace Encurtador.Api.Endpoints;

public static class LinkEndpoints
{
    public static void MapLinkEndpoints(this WebApplication app)
    {
        app.MapPost("/links", async Task<IResult> (
            CreateLinkRequest request,
            LinkService service,
            IOptions<ShortenerOptions> options,
            CancellationToken cancellationToken) =>
        {
            var created = await service.CreateAsync(
                new CreateLinkInput(request.Url, request.Code, request.ExpiresAt),
                cancellationToken);

            var shortUrl = $"{options.Value.BaseUrl.TrimEnd('/')}/{created.Code}";
            return Results.Created(shortUrl, new CreateLinkResponse(
                created.Code, shortUrl, created.DestinationUrl, created.AccessCount, created.ExpiresAt));
        });

        app.MapGet("/links/{code}/stats", async Task<IResult> (
            string code,
            LinkService service,
            CancellationToken cancellationToken) =>
            Results.Ok(await service.GetStatsAsync(code, cancellationToken)));
    }
}

public sealed record CreateLinkRequest(string? Url, string? Code, DateTimeOffset? ExpiresAt);

public sealed record CreateLinkResponse(
    string Code,
    string ShortUrl,
    string Url,
    long AccessCount,
    DateTimeOffset? ExpiresAt);
