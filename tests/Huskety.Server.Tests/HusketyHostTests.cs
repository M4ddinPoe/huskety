using Huskety.Server.Api.Composition;
using Huskety.Server.Application.Setup;
using Huskety.Server.Application.Startup;
using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Logging;

namespace Huskety.Server.Tests;

public sealed class HusketyHostTests : IDisposable
{
    private readonly CapturingLoggerProvider _log = new();

    public void Dispose() => _log.Dispose();

    private async Task<int> RunAsync(string connectionString, Exception? bootstrapFailure = null)
    {
        var builder = WebApplication.CreateBuilder();
        builder.Configuration.AddInMemoryCollection(new Dictionary<string, string?> { ["HUSKETY_DB"] = connectionString });
        builder.Logging.ClearProviders().AddProvider(_log);
        builder.AddHuskety();
        if (bootstrapFailure is not null)
        {
            builder.Services.Replace(ServiceDescriptor.Scoped<IServerBootstrap>(_ => new FailingBootstrap(bootstrapFailure)));
        }

        await using var app = builder.Build();
        return await app.RunHusketyAsync();
    }

    [Fact]
    public async Task RunHusketyAsync_UnerwarteterFehlerBeimStart_MeldetIhnUndLiefertEins()
    {
        var exitCode = await RunAsync("Host=localhost;Database=unused", new TimeoutException());

        Assert.Equal(1, exitCode);
        Assert.Contains(_log.Messages, message => message.Contains("unerwarteten Fehler", StringComparison.Ordinal));
    }

    [Fact]
    public async Task RunHusketyAsync_UngueltigerConnectionString_LiefertEinsOhneInhalteZuLoggen()
    {
        var exitCode = await RunAsync("Host=localhost;Password=abc;geheim=1");

        Assert.Equal(1, exitCode);
        Assert.Contains(_log.Messages, message => message.Contains("HUSKETY_DB", StringComparison.Ordinal));
        Assert.DoesNotContain(_log.Messages, message => message.Contains("geheim", StringComparison.OrdinalIgnoreCase));
    }

    private sealed class FailingBootstrap(Exception failure) : IServerBootstrap
    {
        public Task<IssuedSetupCode?> RunAsync(CancellationToken cancellationToken) =>
            Task.FromException<IssuedSetupCode?>(failure);
    }
}
