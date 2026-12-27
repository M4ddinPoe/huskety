using Huskety.Server.Application.Abstractions;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;

namespace Huskety.Server.Tests;

/// <summary>Die Datenbank ist beim Start noch nicht bereit und wird es erst spaeter.</summary>
[Collection(PostgresGroup.Name)]
[Trait("Category", "Integration")]
public sealed class DatabaseStartupTests(PostgresFixture postgres)
{
    [Fact]
    public async Task MigrateAsync_DatenbankErstSpaeterBereit_MigriertNachErneutemVersuch()
    {
        var database = await postgres.CreateDatabaseAsync();
        SetAcceptsConnections(database, accepts: false);
        var time = new SkippingTimeProvider(() => SetAcceptsConnections(database, accepts: true));
        await using var services = PostgresMigratorTests.CreateServices(database, time);
        await using var scope = services.CreateAsyncScope();

        await scope.ServiceProvider.GetRequiredService<IDatabaseMigrator>()
            .MigrateAsync(TestContext.Current.CancellationToken);

        Assert.Equal(1, time.Delays);
        var users = scope.ServiceProvider.GetRequiredService<IUserRepository>();
        Assert.False(await users.AnyAdminAsync(TestContext.Current.CancellationToken));
    }

    private static void SetAcceptsConnections(string connectionString, bool accepts)
    {
        var target = new NpgsqlConnectionStringBuilder(connectionString);
        var name = target.Database;
        target.Database = "postgres";
        using var connection = new NpgsqlConnection(target.ConnectionString);
        connection.Open();
        using var command = new NpgsqlCommand($"ALTER DATABASE {name} ALLOW_CONNECTIONS {accepts}", connection);
        command.ExecuteNonQuery();
    }
}
