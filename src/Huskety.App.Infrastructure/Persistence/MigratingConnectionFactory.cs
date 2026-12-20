using Huskety.App.Application.Abstractions;
using Microsoft.Data.Sqlite;

namespace Huskety.App.Infrastructure.Persistence;

/// <summary>
/// Stellt vor der ersten Verbindung sicher, dass das Schema aktuell ist. So scheitert kein
/// Repository-Zugriff auf einer frischen Datenbank, auch wenn der Start keine Migration anstoesst.
/// Schlaegt die Migration fehl, wird beim naechsten Zugriff erneut versucht.
/// </summary>
internal sealed class MigratingConnectionFactory(ISqliteConnectionFactory inner, IDatabaseMigrator migrator)
    : ISqliteConnectionFactory, IDisposable
{
    private readonly SemaphoreSlim _gate = new(1, 1);
    private volatile bool _migrated;

    public async Task<SqliteConnection> OpenAsync(CancellationToken cancellationToken)
    {
        await EnsureMigratedAsync(cancellationToken);
        return await inner.OpenAsync(cancellationToken);
    }

    public void Dispose() => _gate.Dispose();

    private async Task EnsureMigratedAsync(CancellationToken cancellationToken)
    {
        if (_migrated)
        {
            return;
        }

        await _gate.WaitAsync(cancellationToken);
        try
        {
            if (!_migrated)
            {
                await migrator.MigrateAsync(cancellationToken);
                _migrated = true;
            }
        }
        finally
        {
            _gate.Release();
        }
    }
}
