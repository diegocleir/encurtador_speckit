using Encurtador.Api.Domain;

namespace Encurtador.Api.Application;

public interface ILinkStore
{
    Task<bool> CodeExistsAsync(string code, CancellationToken cancellationToken);

    Task<ShortLink?> FindAsync(string code, CancellationToken cancellationToken);

    Task AddAsync(ShortLink link, CancellationToken cancellationToken);

    Task IncrementAccessAsync(string code, CancellationToken cancellationToken);
}
