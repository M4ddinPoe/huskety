namespace Huskety.Server.Application.Ai;

/// <summary>Bestimmt den KI-Anbieter fuer ein Konto. Bisher gibt es nur den Anbieter des Admins fuer alle (US-601a).</summary>
public interface IAiProviderResolver
{
    /// <summary>Der zu nutzende Anbieter oder <c>null</c> ("keiner").</summary>
    Task<AiProvider?> ResolveAsync(Guid userId, CancellationToken cancellationToken);
}
