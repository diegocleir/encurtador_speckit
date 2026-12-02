using Encurtador.Api.Domain;
using Microsoft.Extensions.Options;

namespace Encurtador.Api.Application;

public sealed class LinkService
{
    private const int MaxCodeAttempts = 5;

    private readonly ILinkStore _store;
    private readonly ShortenerOptions _options;
    private readonly TimeProvider _time;
    private readonly Func<string> _generateCode;

    public LinkService(
        ILinkStore store,
        IOptions<ShortenerOptions> options,
        TimeProvider time,
        Func<string> generateCode)
    {
        _store = store;
        _options = options.Value;
        _time = time;
        _generateCode = generateCode;
    }

    public async Task<CreatedLink> CreateAsync(CreateLinkInput input, CancellationToken cancellationToken)
    {
        DestinationUrlRules.Validate(input.Url, _options.BaseUrl);

        var now = _time.GetUtcNow();
        if (input.ExpiresAt.HasValue && input.ExpiresAt.Value <= now)
        {
            throw new LinkValidationException("A data de expiração deve estar no futuro.");
        }

        return input.Code is null
            ? await CreateWithGeneratedCodeAsync(input, now, cancellationToken)
            : await CreateWithCustomCodeAsync(input, now, cancellationToken);
    }

    public async Task<RedirectResolution> ResolveForRedirectAsync(string code, CancellationToken cancellationToken)
    {
        var link = await _store.FindAsync(code, cancellationToken);
        if (link is null)
        {
            return RedirectResolution.NotFound;
        }

        if (link.IsExpired(_time.GetUtcNow()))
        {
            return RedirectResolution.Expired;
        }

        await _store.IncrementAccessAsync(code, cancellationToken);
        return RedirectResolution.FoundAt(link.DestinationUrl);
    }

    public async Task<LinkStats> GetStatsAsync(string code, CancellationToken cancellationToken)
    {
        var link = await _store.FindAsync(code, cancellationToken)
            ?? throw new LinkNotFoundException(code);

        return new LinkStats(
            link.Code,
            link.DestinationUrl,
            link.AccessCount,
            link.ExpiresAt,
            link.IsExpired(_time.GetUtcNow()));
    }

    private async Task<CreatedLink> CreateWithCustomCodeAsync(
        CreateLinkInput input, DateTimeOffset now, CancellationToken cancellationToken)
    {
        var code = input.Code!;
        if (!CodeRules.IsValid(code))
        {
            throw new LinkValidationException(
                "O código deve ter entre 4 e 20 caracteres e conter apenas letras e números.");
        }

        // RN-1: a unicidade inclui links expirados — códigos nunca são reutilizados.
        if (await _store.CodeExistsAsync(code, cancellationToken))
        {
            throw new CodeInUseException(code);
        }

        var link = new ShortLink(code, input.Url!, now, input.ExpiresAt);
        await _store.AddAsync(link, cancellationToken);
        return ToCreated(link);
    }

    private async Task<CreatedLink> CreateWithGeneratedCodeAsync(
        CreateLinkInput input, DateTimeOffset now, CancellationToken cancellationToken)
    {
        // A constraint UNIQUE do banco é a garantia real de RN-1; colisão de código
        // gerado dispara nova tentativa (ver research.md D5).
        for (var attempt = 1; ; attempt++)
        {
            var link = new ShortLink(_generateCode(), input.Url!, now, input.ExpiresAt);
            try
            {
                await _store.AddAsync(link, cancellationToken);
                return ToCreated(link);
            }
            catch (CodeInUseException) when (attempt < MaxCodeAttempts)
            {
            }
        }
    }

    private static CreatedLink ToCreated(ShortLink link) =>
        new(link.Code, link.DestinationUrl, link.AccessCount, link.ExpiresAt, link.CreatedAt);
}
