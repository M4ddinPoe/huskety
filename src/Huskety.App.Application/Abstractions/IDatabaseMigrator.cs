namespace Huskety.App.Application.Abstractions;

/// <summary>Bringt die lokale Datenbank beim Start auf den aktuellen Schemastand, ohne Daten zu verlieren.</summary>
public interface IDatabaseMigrator
{
    Task MigrateAsync(CancellationToken cancellationToken);
}
