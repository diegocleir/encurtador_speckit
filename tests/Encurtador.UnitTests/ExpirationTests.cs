using Encurtador.Api.Application;
using Encurtador.Api.Domain;
using Encurtador.UnitTests.Fakes;

namespace Encurtador.UnitTests;

public class ExpirationTests
{
    private static CreateLinkInput ExpiringRequest(DateTimeOffset expiresAt) =>
        new("https://example.com/pagina", Code: null, expiresAt);

    [Fact]
    public async Task CreateAsync_ExpirationInThePast_IsRejected()
    {
        var service = TestServices.Create();

        var exception = await Assert.ThrowsAsync<LinkValidationException>(
            () => service.CreateAsync(ExpiringRequest(TestServices.Now.AddHours(-1)), CancellationToken.None));

        Assert.Equal("A data de expiração deve estar no futuro.", exception.Message);
    }

    [Fact]
    public async Task CreateAsync_ExpirationAtExactCurrentInstant_IsRejected()
    {
        var service = TestServices.Create();

        await Assert.ThrowsAsync<LinkValidationException>(
            () => service.CreateAsync(ExpiringRequest(TestServices.Now), CancellationToken.None));
    }

    [Fact]
    public async Task ResolveForRedirectAsync_BeforeExpiration_RedirectsAndCounts()
    {
        var store = new FakeLinkStore();
        var time = new FakeTimeProvider(TestServices.Now);
        var service = TestServices.Create(store, time);
        var created = await service.CreateAsync(
            ExpiringRequest(TestServices.Now.AddMinutes(10)), CancellationToken.None);

        time.UtcNow = TestServices.Now.AddMinutes(5);
        var resolution = await service.ResolveForRedirectAsync(created.Code, CancellationToken.None);

        Assert.Equal(RedirectStatus.Found, resolution.Status);
        Assert.Equal("https://example.com/pagina", resolution.DestinationUrl);
        Assert.Equal(1, (await service.GetStatsAsync(created.Code, CancellationToken.None)).AccessCount);
    }

    [Fact]
    public async Task ResolveForRedirectAsync_AtExactExpirationInstant_IsExpiredAndDoesNotCount()
    {
        var store = new FakeLinkStore();
        var time = new FakeTimeProvider(TestServices.Now);
        var service = TestServices.Create(store, time);
        var expiresAt = TestServices.Now.AddMinutes(10);
        var created = await service.CreateAsync(ExpiringRequest(expiresAt), CancellationToken.None);

        // Fronteira: "deixa de funcionar no instante indicado" (RF-6).
        time.UtcNow = expiresAt;
        var resolution = await service.ResolveForRedirectAsync(created.Code, CancellationToken.None);

        Assert.Equal(RedirectStatus.Expired, resolution.Status);
        Assert.Equal(0, (await service.GetStatsAsync(created.Code, CancellationToken.None)).AccessCount);
    }

    [Fact]
    public async Task GetStatsAsync_ExpiredLink_KeepsHistoryAndReportsExpired()
    {
        var store = new FakeLinkStore();
        var time = new FakeTimeProvider(TestServices.Now);
        var service = TestServices.Create(store, time);
        var created = await service.CreateAsync(
            ExpiringRequest(TestServices.Now.AddMinutes(10)), CancellationToken.None);
        await service.ResolveForRedirectAsync(created.Code, CancellationToken.None);

        time.UtcNow = TestServices.Now.AddMinutes(11);
        var stats = await service.GetStatsAsync(created.Code, CancellationToken.None);

        Assert.True(stats.Expired);
        Assert.Equal(1, stats.AccessCount);
    }

    [Fact]
    public async Task CreateAsync_CodeOfExpiredLink_IsStillUnavailable()
    {
        var time = new FakeTimeProvider(TestServices.Now);
        var service = TestServices.Create(time: time);
        await service.CreateAsync(
            new CreateLinkInput("https://example.com/a", "Promo2026", TestServices.Now.AddMinutes(10)),
            CancellationToken.None);

        // RN-1: código nunca é reutilizado, mesmo após expirar.
        time.UtcNow = TestServices.Now.AddMinutes(11);
        await Assert.ThrowsAsync<CodeInUseException>(
            () => service.CreateAsync(
                new CreateLinkInput("https://example.com/b", "Promo2026", ExpiresAt: null),
                CancellationToken.None));
    }
}
