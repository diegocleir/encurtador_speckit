using Encurtador.Api.Application;
using Encurtador.Api.Domain;

namespace Encurtador.UnitTests.Fakes;

internal sealed class FakeLinkStore : ILinkStore
{
    private readonly List<ShortLink> _links = [];

    // Comparação Ordinal: caso-sensível, como o PostgreSQL (RF-3).
    public Task<bool> CodeExistsAsync(string code, CancellationToken cancellationToken) =>
        Task.FromResult(_links.Any(link => string.Equals(link.Code, code, StringComparison.Ordinal)));

    public Task<ShortLink?> FindAsync(string code, CancellationToken cancellationToken) =>
        Task.FromResult(_links.FirstOrDefault(link => string.Equals(link.Code, code, StringComparison.Ordinal)));

    public Task AddAsync(ShortLink link, CancellationToken cancellationToken)
    {
        if (_links.Any(existing => string.Equals(existing.Code, link.Code, StringComparison.Ordinal)))
        {
            throw new CodeInUseException(link.Code);
        }

        _links.Add(link);
        return Task.CompletedTask;
    }

    public Task IncrementAccessAsync(string code, CancellationToken cancellationToken)
    {
        _links.Single(link => string.Equals(link.Code, code, StringComparison.Ordinal)).RegisterAccess();
        return Task.CompletedTask;
    }
}
