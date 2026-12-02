namespace Encurtador.IntegrationTests;

/// <summary>Relógio controlável: permite avançar o tempo até instantes de expiração.</summary>
public sealed class TestTimeProvider : TimeProvider
{
    public DateTimeOffset UtcNow { get; set; } = DateTimeOffset.UtcNow;

    public override DateTimeOffset GetUtcNow() => UtcNow;
}
