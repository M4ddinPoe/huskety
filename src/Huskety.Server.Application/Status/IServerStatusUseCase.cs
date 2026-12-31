namespace Huskety.Server.Application.Status;

/// <summary>Gesundheit und Zustand des Servers (US-703).</summary>
public interface IServerStatusUseCase
{
    /// <summary><c>true</c>, wenn die Datenbank erreichbar ist.</summary>
    Task<bool> IsHealthyAsync(CancellationToken cancellationToken);

    Task<ServerStatus> GetAsync(CancellationToken cancellationToken);
}
