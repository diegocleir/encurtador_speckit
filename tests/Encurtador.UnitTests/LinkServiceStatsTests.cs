using Encurtador.Api.Application;
using Encurtador.Api.Domain;
using Encurtador.UnitTests.Fakes;

namespace Encurtador.UnitTests;

public class LinkServiceStatsTests
{
    [Fact]
    public async Task GetStatsAsync_NewLink_ReturnsZeroAccesses()
    {
        var service = TestServices.Create();
        await service.CreateAsync(new CreateLinkInput("https://example.com", "novoLink", null), CancellationToken.None);

        var stats = await service.GetStatsAsync("novoLink", CancellationToken.None);

        Assert.Equal(0, stats.AccessCount);
        Assert.False(stats.Expired);
        Assert.Null(stats.ExpiresAt);
    }

    [Fact]
    public async Task GetStatsAsync_AfterValidAccesses_ReturnsExactTotal()
    {
        var store = new FakeLinkStore();
        var service = TestServices.Create(store);
        await service.CreateAsync(new CreateLinkInput("https://example.com", "meuLink", null), CancellationToken.None);

        for (var access = 0; access < 3; access++)
        {
            await service.ResolveForRedirectAsync("meuLink", CancellationToken.None);
        }

        var stats = await service.GetStatsAsync("meuLink", CancellationToken.None);
        Assert.Equal(3, stats.AccessCount);
    }

    [Fact]
    public async Task GetStatsAsync_RepeatedAccessesFromSameVisitor_EachCounts()
    {
        var store = new FakeLinkStore();
        var service = TestServices.Create(store);
        await service.CreateAsync(new CreateLinkInput("https://example.com", "meuLink", null), CancellationToken.None);

        // Repetições contam: não há deduplicação por visitante (RF-5).
        await service.ResolveForRedirectAsync("meuLink", CancellationToken.None);
        await service.ResolveForRedirectAsync("meuLink", CancellationToken.None);

        Assert.Equal(2, (await service.GetStatsAsync("meuLink", CancellationToken.None)).AccessCount);
    }

    [Fact]
    public async Task GetStatsAsync_UnknownCode_ThrowsNotFoundWithPortugueseMessage()
    {
        var service = TestServices.Create();

        var exception = await Assert.ThrowsAsync<LinkNotFoundException>(
            () => service.GetStatsAsync("inexistente", CancellationToken.None));

        Assert.Equal("Nenhum link existe com o código 'inexistente'.", exception.Message);
    }

    [Fact]
    public async Task ResolveForRedirectAsync_UnknownCode_DoesNotTouchAnyCounter()
    {
        var store = new FakeLinkStore();
        var service = TestServices.Create(store);
        await service.CreateAsync(new CreateLinkInput("https://example.com", "meuLink", null), CancellationToken.None);

        var resolution = await service.ResolveForRedirectAsync("outroCodigo", CancellationToken.None);

        Assert.Equal(RedirectStatus.NotFound, resolution.Status);
        Assert.Equal(0, (await service.GetStatsAsync("meuLink", CancellationToken.None)).AccessCount);
    }
}
