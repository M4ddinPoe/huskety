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
    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.ConfigureAppConfiguration((_, configuration) =>
            configuration.AddInMemoryCollection(new Dictionary<string, string?> { ["HUSKETY_DB"] = connectionString }));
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
        public Task<string?> RunAsync(CancellationToken cancellationToken) => Task.FromResult<string?>(null);
    }
}
