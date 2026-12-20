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
        if (Directory.Exists(_directory))
        {
            Directory.Delete(_directory, recursive: true);
        }
    }
}
