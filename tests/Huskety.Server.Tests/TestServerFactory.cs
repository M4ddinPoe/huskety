using Huskety.Server.Api.Composition;
using Huskety.Server.Application.Setup;
using Huskety.Server.Application.Startup;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace Huskety.Server.Tests;

/// <summary>Server fuer Tests. Ohne <paramref name="useRealBootstrap"/> startet er ohne Datenbank.</summary>
internal sealed class TestServerFactory(string connectionString, bool useRealBootstrap = false, params ILoggerProvider[] loggers)
    : WebApplicationFactory<Program>
{
    /// <summary>Ablage des Einrichtungscodes. Jeder Test-Server braucht eine eigene Datei.</summary>
    public string SetupCodeFile { get; } = Path.Combine(Path.GetTempPath(), $"huskety-setup-code-{Guid.NewGuid():N}");

    /// <summary>Schluessel fuer Data Protection statt /data/keys.</summary>
    public string KeysDirectory { get; } = Path.Combine(Path.GetTempPath(), $"huskety-keys-{Guid.NewGuid():N}");

    /// <summary>Feste Uhr statt der Systemzeit, damit Tests rund um Datum und Uhrzeit nicht von der Tageszeit abhaengen.</summary>
    public TimeProvider? Clock { get; init; }

    /// <summary>Weitere Umgebungsvariablen, etwa HUSKETY_OUTBOUND_ALLOW oder HUSKETY_NTFY_DEFAULT_URL.</summary>
    public IReadOnlyDictionary<string, string?> Settings { get; init; } = new Dictionary<string, string?>();

    /// <summary>Aenderungen an den Diensten nach der Registrierung des Servers, etwa ein kuerzeres Zeitlimit.</summary>
    public Action<IServiceCollection>? ExtraServices { get; init; }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        if (ExtraServices is { } configure)
        {
            builder.ConfigureServices(configure);
        }

        if (Clock is { } clock)
        {
            builder.ConfigureServices(services => services.Replace(ServiceDescriptor.Singleton(clock)));
        }

        // Erinnerungen stoesst der Test selbst an, sonst liefe ein Durchgang zu unbestimmter Zeit dazwischen.
        builder.ConfigureServices(services => services.Remove(services.Single(
            descriptor => descriptor.ServiceType == typeof(IHostedService)
                && descriptor.ImplementationType == typeof(ReminderDeliveryService))));
        // /data/keys gibt es nur im Container, jeder Test-Server bekommt ein eigenes Schluesselverzeichnis.
        builder.ConfigureServices(services => services.AddDataProtection().PersistKeysToFileSystem(new DirectoryInfo(KeysDirectory)));
        builder.ConfigureAppConfiguration((_, configuration) =>
            configuration.AddInMemoryCollection(new Dictionary<string, string?>(Settings)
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
