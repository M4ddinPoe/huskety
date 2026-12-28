using Huskety.Server.Application.Setup;

namespace Huskety.Server.Application.Startup;

/// <summary>Arbeiten vor dem ersten Request: Migrationen und Einrichtungscode.</summary>
public interface IServerBootstrap
{
    /// <summary>Liefert den neuen Einrichtungscode, solange es noch keinen Admin gibt, sonst null.</summary>
    /// <exception cref="StartupException">Die Datenbank ist nicht bereit oder eine Migration schlaegt fehl.</exception>
    Task<IssuedSetupCode?> RunAsync(CancellationToken cancellationToken);
}
