using Microsoft.Data.Sqlite;

namespace Huskety.App.Infrastructure.Persistence;

internal interface ISqliteConnectionFactory
{
    /// <summary>Oeffnet eine neue Verbindung; der Aufrufer gibt sie wieder frei.</summary>
    Task<SqliteConnection> OpenAsync(CancellationToken cancellationToken);
}
