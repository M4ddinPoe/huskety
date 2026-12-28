using Huskety.Server.Application.Setup;
using Huskety.Server.Application.Startup;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Logging;

namespace Huskety.Server.Tests;

/// <summary>Server fuer Tests. Ohne <paramref name="useRealBootstrap"/> startet er ohne Datenbank.</summary>
internal sealed class TestServerFactory(string connectionString, bool useRealBootstrap = false, params ILoggerProvider[] loggers)
    : WebApplicationFactory<Program>
{
    /// <summary>Ablage des Einrichtungscodes. Jeder Test-Server braucht eine eigene Datei.</summary>
    public string SetupCodeFile { get; } = Path.Combine(Path.GetTempPath(), $"huskety-setup-code-{Guid.NewGuid():N}");

    /// <summary>Feste Uhr statt der Systemzeit, damit Tests rund um Datum und Uhrzeit nicht von der Tageszeit abhaengen.</summary>
    public TimeProvider? Clock { get; init; }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        if (Clock is { } clock)
        {
            builder.ConfigureServices(services => services.Replace(ServiceDescriptor.Singleton(clock)));
        }

        builder.ConfigureAppConfiguration((_, configuration) =>
            configuration.AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["HUSKETY_DB"] = connectionString,
                ["HUSKETY_SETUP_CODE_FILE"] = SetupCodeFile,
            }));
        builder.ConfigureLogging(logging =>
        {
            foreach (var provider in loggers)
            {
                logging.AddProvider(provider);
            }
        });
        if (!useRealBootstrap)
        {
            builder.ConfigureServices(services =>
                services.Replace(ServiceDescriptor.Scoped<IServerBootstrap, NoBootstrap>()));
        }
    }

    private sealed class NoBootstrap : IServerBootstrap
    {
        public Task<IssuedSetupCode?> RunAsync(CancellationToken cancellationToken) =>
            Task.FromResult<IssuedSetupCode?>(null);
    }
}
