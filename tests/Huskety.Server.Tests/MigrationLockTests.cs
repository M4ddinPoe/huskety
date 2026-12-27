using Huskety.Server.Application.Abstractions;
using Huskety.Server.Application.Startup;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;

namespace Huskety.Server.Tests;

/// <summary>Haengt eine andere Instanz in der Migration, soll der Start nach einer Frist scheitern statt ewig zu warten.</summary>
[Collection(PostgresGroup.Name)]
[Trait("Category", "Integration")]
public sealed class MigrationLockTests(PostgresFixture postgres)
{
    private const long _advisoryLockKey = 0x4855534B45545931; // "HUSKETY1"

    [Fact]
    public async Task MigrateAsync_LockWirdVonAndererInstanzGehalten_MeldetStartfehlerNachZweiMinuten()
    {
        var ct = TestContext.Current.CancellationToken;
        var database = await postgres.CreateDatabaseAsync();
        await using var holder = new NpgsqlConnection(database);
        await holder.OpenAsync(ct);
        await using var hold = new NpgsqlCommand($"SELECT pg_advisory_lock({_advisoryLockKey})", holder);
        await hold.ExecuteNonQueryAsync(ct);
        var time = new SkippingTimeProvider();
        var start = time.GetUtcNow();
        await using var services = PostgresMigratorTests.CreateServices(database, time);
        await using var scope = services.CreateAsyncScope();
        var migrator = scope.ServiceProvider.GetRequiredService<IDatabaseMigrator>();

        var exception = await Assert.ThrowsAsync<StartupException>(() => migrator.MigrateAsync(ct));

        Assert.Contains("Migrations-Sperre", exception.Message, StringComparison.Ordinal);
        Assert.Equal(TimeSpan.FromSeconds(120), time.GetUtcNow() - start);
    }
}
