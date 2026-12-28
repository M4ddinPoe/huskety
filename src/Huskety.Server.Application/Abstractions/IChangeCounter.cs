namespace Huskety.Server.Application.Abstractions;

/// <summary>Der Stand des Aenderungszaehlers eines Kontos.</summary>
public interface IChangeCounter
{
    /// <summary>Die zuletzt vergebene Aenderungsnummer des Kontos (0, wenn es noch keine gibt).</summary>
    Task<long> LatestAsync(Guid ownerId, CancellationToken cancellationToken);
}
