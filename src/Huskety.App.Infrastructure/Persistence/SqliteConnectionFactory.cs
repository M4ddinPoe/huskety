using Huskety.App.Application.Abstractions;
using Microsoft.Data.Sqlite;

namespace Huskety.App.Infrastructure.Persistence;

internal sealed class SqliteConnectionFactory(IDatabasePathProvider paths) : ISqliteConnectionFactory
{
    private const int _busyTimeoutSeconds = 30;

    public async Task<SqliteConnection> OpenAsync(CancellationToken cancellationToken)
    {
        var path = paths.DatabasePath;
        var directory = Path.GetDirectoryName(path);
        if (!string.IsNullOrEmpty(directory))
        {
            Directory.CreateDirectory(directory);
        }

        var builder = new SqliteConnectionStringBuilder
        {
            DataSource = path,
            Mode = SqliteOpenMode.ReadWriteCreate,
            Pooling = false,
            DefaultTimeout = _busyTimeoutSeconds,
        };
        var connection = new SqliteConnection(builder.ConnectionString);
        try
        {
            await connection.OpenAsync(cancellationToken);
            await using var command = connection.CreateCommand();

            // Warten statt sofort "database is locked": Hintergrund-Sync und Nutzeraenderungen schreiben
            // ueber getrennte Verbindungen. WAL laesst Lesen waehrend eines Schreibens zu.
            command.CommandText = $"PRAGMA busy_timeout = {_busyTimeoutSeconds * 1000}; PRAGMA journal_mode = WAL; PRAGMA synchronous = NORMAL;";
            await command.ExecuteNonQueryAsync(cancellationToken);
        }
        catch
        {
            await connection.DisposeAsync();
            throw;
        }

        return connection;
    }
}
