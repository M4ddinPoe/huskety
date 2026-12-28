namespace Huskety.Server.Application.Abstractions;

/// <summary>Ein Abonnement von <see cref="IChangeFeed"/>. Dispose beendet es.</summary>
public interface IChangeSubscription : IDisposable
{
    /// <summary>
    /// Die hoechsten Nummern neuer Aenderungen, bei schnellen Folgen nur die neueste. Die Folge endet, wenn die Quelle
    /// Meldungen verpasst haben kann (z. B. nach einer Unterbrechung zur Datenbank); der Abonnent beginnt dann neu.
    /// </summary>
    IAsyncEnumerable<long> ReadAllAsync(CancellationToken cancellationToken);
}
