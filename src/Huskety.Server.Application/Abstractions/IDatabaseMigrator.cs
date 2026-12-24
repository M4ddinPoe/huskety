namespace Huskety.Server.Application.Abstractions;

/// <summary>Bringt die Datenbank beim Start auf den aktuellen Stand.</summary>
public interface IDatabaseMigrator
{
    /// <summary>
    /// Wartet bis zu 60 Sekunden auf die Datenbank und wendet die Migrationen unter einer Sperre an.
    /// </summary>
    /// <exception cref="Startup.StartupException">Die Datenbank ist nicht erreichbar oder eine Migration schlaegt fehl.</exception>
    Task MigrateAsync(CancellationToken cancellationToken);
}
