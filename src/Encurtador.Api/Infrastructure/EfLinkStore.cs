using Encurtador.Api.Application;
using Encurtador.Api.Domain;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace Encurtador.Api.Infrastructure;

public sealed class EfLinkStore(AppDbContext db) : ILinkStore
{
    public Task<bool> CodeExistsAsync(string code, CancellationToken cancellationToken) =>
        db.Links.AnyAsync(link => link.Code == code, cancellationToken);

    public Task<ShortLink?> FindAsync(string code, CancellationToken cancellationToken) =>
        db.Links.AsNoTracking().FirstOrDefaultAsync(link => link.Code == code, cancellationToken);

    public async Task AddAsync(ShortLink link, CancellationToken cancellationToken)
    {
        db.Links.Add(link);
        try
        {
            await db.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException ex) when (ex.InnerException is PostgresException
        {
            SqlState: PostgresErrorCodes.UniqueViolation
        })
        {
            throw new CodeInUseException(link.Code);
        }
    }

    // Incremento atômico em uma única viagem ao banco — sem lost update (research.md D4).
    public Task IncrementAccessAsync(string code, CancellationToken cancellationToken) =>
        db.Links
            .Where(link => link.Code == code)
            .ExecuteUpdateAsync(
                update => update.SetProperty(link => link.AccessCount, link => link.AccessCount + 1),
                cancellationToken);
}
