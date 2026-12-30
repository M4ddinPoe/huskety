namespace Huskety.Server.Application.Ai;

/// <summary>
/// Bestimmt den KI-Anbieter fuer ein Konto: den eigenen Zugang (US-602a), sonst den des Admins fuer alle (US-601a).
/// Hat der Admin eigene Zugaenge abgeschaltet, zaehlen gespeicherte eigene Zugaenge nicht.
/// </summary>
public interface IAiProviderResolver
{
    /// <summary>Der zu nutzende Anbieter oder <c>null</c> ("keiner").</summary>
    Task<AiProvider?> ResolveAsync(Guid userId, CancellationToken cancellationToken);
}
