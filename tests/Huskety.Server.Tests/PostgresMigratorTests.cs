using Huskety.Server.Application.Abstractions;
using Huskety.Server.Application.Configuration;
using Huskety.Server.Application.Startup;
using Huskety.Server.Infrastructure;
using Microsoft.Extensions.DependencyInjection;

namespace Huskety.Server.Tests;

public sealed class PostgresMigratorTests
{
    // Port 1 ist nie belegt, die Verbindung wird sofort abgelehnt.
    private const string _unreachable = "Host=127.0.0.1;Port=1;Database=huskety;Username=huskety";

    internal static ServiceProvider CreateServices(string connectionString, TimeProvider time) =>
        new ServiceCollection()
            .AddLogging()
            .AddSingleton(time)
            .AddSingleton(new HusketySettings(connectionString, null, "UTC", [], []))
            .AddServerInfrastructure()
            .BuildServiceProvider();

    [Fact]
    public async Task MigrateAsync_DatenbankNichtErreichbar_VersuchtEsSechzigSekundenUndMeldetDannDenFehler()
    {
        var time = new SkippingTimeProvider();
        var start = time.GetUtcNow();
        await using var services = CreateServices(_unreachable, time);
        await using var scope = services.CreateAsyncScope();
        var migrator = scope.ServiceProvider.GetRequiredService<IDatabaseMigrator>();

        var exception = await Assert.ThrowsAsync<StartupException>(
            () => migrator.MigrateAsync(TestContext.Current.CancellationToken));

        Assert.Contains("nicht erreichbar", exception.Message, StringComparison.Ordinal);
        Assert.Equal(TimeSpan.FromSeconds(60), time.GetUtcNow() - start);
        Assert.Equal(30, time.Delays);
    }
}
