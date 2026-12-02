using Encurtador.Api.Application;
using Encurtador.Api.Domain;
using Microsoft.Extensions.Options;

namespace Encurtador.UnitTests.Fakes;

internal static class TestServices
{
    public const string BaseUrl = "http://localhost:5000";

    public static readonly DateTimeOffset Now =
        new(2026, 12, 2, 12, 0, 0, TimeSpan.Zero);

    public static LinkService Create(
        FakeLinkStore? store = null,
        FakeTimeProvider? time = null,
        Func<string>? generateCode = null) =>
        new(
            store ?? new FakeLinkStore(),
            Options.Create(new ShortenerOptions { BaseUrl = BaseUrl }),
            time ?? new FakeTimeProvider(Now),
            generateCode ?? CodeGenerator.Generate);
}
