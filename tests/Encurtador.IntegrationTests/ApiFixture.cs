using Encurtador.Api.Infrastructure;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Testcontainers.PostgreSql;

namespace Encurtador.IntegrationTests;

/// <summary>Um container PostgreSQL real por suíte de testes (research.md D9).</summary>
public sealed class PostgresContainerFixture : IAsyncLifetime
{
    private readonly PostgreSqlContainer _container = new PostgreSqlBuilder()
        .WithImage("postgres:17")
        .Build();

    public string ConnectionString => _container.GetConnectionString();

    public Task InitializeAsync() => _container.StartAsync();

    public async Task DisposeAsync() => await _container.DisposeAsync();
}

public sealed class ApiFixture : IAsyncLifetime
{
    private readonly PostgresContainerFixture _postgres = new();

    public EncurtadorApiFactory Factory { get; private set; } = null!;

    public string ConnectionString => _postgres.ConnectionString;

    public TestTimeProvider Time { get; private set; } = null!;

    public async Task InitializeAsync()
    {
        await _postgres.InitializeAsync();
        Time = new TestTimeProvider();
        Factory = new EncurtadorApiFactory(_postgres.ConnectionString, Time);
        _ = Factory.CreateDefaultClient(); // força o host a subir
        await using var scope = Factory.Services.CreateAsyncScope();
        await scope.ServiceProvider.GetRequiredService<AppDbContext>().Database.MigrateAsync();
    }

    public async Task DisposeAsync() => await Factory.DisposeAsync();
}

[CollectionDefinition("api")]
public sealed class ApiCollection : ICollectionFixture<ApiFixture>
{
}
