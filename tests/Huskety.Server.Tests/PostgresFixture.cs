using Npgsql;
using Testcontainers.PostgreSql;

namespace Huskety.Server.Tests;

/// <summary>Ein echter PostgreSQL-Container (Testcontainers) fuer alle Integrationstests, je Test eine eigene Datenbank.</summary>
public sealed class PostgresFixture : IAsyncLifetime
{
    private readonly PostgreSqlContainer _container = new PostgreSqlBuilder("postgres:17-alpine").Build();

    public async ValueTask InitializeAsync() => await _container.StartAsync();

    public async ValueTask DisposeAsync() => await _container.DisposeAsync();

    /// <summary>Legt eine leere Datenbank an und liefert ihren Connection-String.</summary>
    public async Task<string> CreateDatabaseAsync()
    {
        var name = "huskety_" + Guid.NewGuid().ToString("N");
        await using var connection = new NpgsqlConnection(_container.GetConnectionString());
        await connection.OpenAsync();
        await using var command = new NpgsqlCommand($"CREATE DATABASE {name}", connection);
        await command.ExecuteNonQueryAsync();
        // Ohne Pool, sonst haelt jeder Test-Server idle Verbindungen und PostgreSQL meldet "too many clients".
        return new NpgsqlConnectionStringBuilder(_container.GetConnectionString()) { Database = name, Pooling = false }.ConnectionString;
    }
}
