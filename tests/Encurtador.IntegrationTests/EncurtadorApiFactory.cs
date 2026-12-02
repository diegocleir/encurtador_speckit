using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;

namespace Encurtador.IntegrationTests;

public sealed class EncurtadorApiFactory : WebApplicationFactory<Program>
{
    internal const string BaseUrl = "http://localhost:5000";

    private readonly string _connectionString;
    private readonly TimeProvider _time;

    public EncurtadorApiFactory(string connectionString, TimeProvider time)
    {
        _connectionString = connectionString;
        _time = time;
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseSetting("ConnectionStrings:Default", _connectionString);
        builder.UseSetting("Shortener:BaseUrl", BaseUrl);
        builder.ConfigureServices(services => services.AddSingleton(_time));
    }

    /// <summary>Cliente que NÃO segue redirecionamentos: necessário para observar o 302.</summary>
    public HttpClient NewClient(bool followRedirects = false) =>
        CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = followRedirects });
}
