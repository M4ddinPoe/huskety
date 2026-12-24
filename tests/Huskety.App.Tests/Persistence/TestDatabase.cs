using Huskety.App.Application.Abstractions;
using Huskety.App.Infrastructure.Persistence;

namespace Huskety.App.Tests.Persistence;

/// <summary>Temporaere Datenbankdatei fuer einen Test; wird danach geloescht.</summary>
internal sealed class TestDatabase : IDatabasePathProvider, IDisposable
{
    private readonly string _directory = Path.Combine(Path.GetTempPath(), "huskety-tests-" + Guid.NewGuid().ToString("N"));

    public TestDatabase()
    {
        Connections = new SqliteConnectionFactory(this);
    }

    public string DatabasePath => Path.Combine(_directory, "huskety.db");

    public ISqliteConnectionFactory Connections { get; }

    public SqliteDatabaseMigrator Migrator(IReadOnlyList<string>? scripts = null) =>
        new(Connections, scripts ?? SchemaScripts.All);

    public void Dispose()
    {
        // Hintergrundladevorgaenge des ViewModels koennen noch Dateien anlegen oder offen halten; kurz erneut versuchen.
        for (var attempt = 1; Directory.Exists(_directory); attempt++)
        {
            try
            {
                Directory.Delete(_directory, recursive: true);
            }
            catch (IOException) when (attempt < 10)
            {
                Thread.Sleep(50 * attempt);
            }
            catch (UnauthorizedAccessException) when (attempt < 10)
            {
                Thread.Sleep(50 * attempt);
            }
        }
    }
}
