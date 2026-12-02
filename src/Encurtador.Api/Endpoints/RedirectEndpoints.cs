using Encurtador.Api.Application;

namespace Encurtador.Api.Endpoints;

public static class RedirectEndpoints
{
    public static void MapRedirectEndpoints(this WebApplication app)
    {
        app.MapGet("/{code}", async Task<IResult> (
            string code,
            HttpContext http,
            LinkService service,
            CancellationToken cancellationToken) =>
        {
            var resolution = await service.ResolveForRedirectAsync(code, cancellationToken);
            return resolution.Status switch
            {
                RedirectStatus.Found => RedirectWithNoStore(http, resolution.DestinationUrl!),
                // Mensagens distintas e legíveis por situação (FR-015, FR-016).
                RedirectStatus.Expired => Results.Text(
                    "Este link expirou e não está mais disponível.",
                    statusCode: StatusCodes.Status410Gone),
                _ => Results.Text(
                    "Este link não existe ou foi digitado incorretamente.",
                    statusCode: StatusCodes.Status404NotFound),
            };
        });
    }

    private static IResult RedirectWithNoStore(HttpContext http, string destinationUrl)
    {
        // 302 sem cache permanente: todo acesso chega ao servidor e conta (SC-004).
        http.Response.Headers.CacheControl = "no-store";
        return Results.Redirect(destinationUrl);
    }
}
