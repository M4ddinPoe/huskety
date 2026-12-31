namespace Huskety.Server.Application.Abstractions;

/// <summary>Liest Erreichbarkeit und Kennzahlen der Datenbank, ohne Inhalte der Konten.</summary>
public interface IServerStatusStore
{
    /// <summary><c>false</c>, wenn die Datenbank nicht oder nicht rechtzeitig antwortet. Wirft nicht.</summary>
    Task<bool> CanConnectAsync(CancellationToken cancellationToken);

    Task<ServerStatistics> ReadStatisticsAsync(CancellationToken cancellationToken);
}
