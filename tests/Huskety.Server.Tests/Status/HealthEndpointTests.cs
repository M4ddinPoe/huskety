using System.Net;
using Huskety.Server.Application;
using Npgsql;
using Testcontainers.PostgreSql;

namespace Huskety.Server.Tests.Status;

/// <summary>GET /health gegen erreichbares und gestopptes PostgreSQL (Testcontainers).</summary>
[Collection(PostgresGroup.Name)]
[Trait("Category", "Integration")]
public sealed class HealthEndpointTests(PostgresFixture postgres)
{
    private static readonly CancellationToken _ct = TestContext.Current.CancellationToken;

    private static async Task<(HttpStatusCode Status, string Body)> GetHealthAsync(TestServerFactory factory)
    {
        using var client = factory.CreateClient();
        using var response = await client.GetAsync("/health", _ct);
        return (response.StatusCode, await response.Content.ReadAsStringAsync(_ct));
    }

    [Fact]
    public async Task Health_DatenbankErreichbar_Liefert200UndNurOk()
    {
        await using var factory = new TestServerFactory(await postgres.CreateDatabaseAsync());

        var (status, body) = await GetHealthAsync(factory);

        Assert.Equal(HttpStatusCode.OK, status);
        Assert.Equal("ok", body);
        Assert.DoesNotContain(ServerInfo.ServerVersion, body, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Health_DatenbankGestoppt_Liefert503UndNurUnavailable()
    {
        await using var container = new PostgreSqlBuilder("postgres:17-alpine").Build();
        await container.StartAsync(_ct);
        var connectionString = new NpgsqlConnectionStringBuilder(container.GetConnectionString()) { Pooling = false, Timeout = 3 }
            .ConnectionString;
        await using var factory = new TestServerFactory(connectionString);
        var (before, _) = await GetHealthAsync(factory);

        await container.StopAsync(_ct);
        var (status, body) = await GetHealthAsync(factory);

        Assert.Equal(HttpStatusCode.OK, before);
        Assert.Equal(HttpStatusCode.ServiceUnavailable, status);
        Assert.Equal("unavailable", body);
    }

    [Fact]
    public async Task Health_OhneAnmeldung_WirdNichtUmgeleitet()
    {
        await using var factory = new TestServerFactory(await postgres.CreateDatabaseAsync());
        using var client = factory.CreateClient(new() { AllowAutoRedirect = false });

        using var response = await client.GetAsync("/health", _ct);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("no-store", response.Headers.CacheControl?.ToString());
    }
}
