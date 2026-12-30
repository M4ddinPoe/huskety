using Huskety.Domain.Ai;

namespace Huskety.Server.Application.Abstractions;

/// <summary>Speichert die eigenen KI-Zugaenge der Konten (hoechstens einer je Konto).</summary>
public interface IOwnAiSettingsStore
{
    Task<OwnAiSettings?> FindAsync(Guid userId, CancellationToken cancellationToken);

    /// <summary>Legt an oder ersetzt. Mit <paramref name="keepKey"/> bleibt ein gespeicherter Schluessel unveraendert.</summary>
    Task UpsertAsync(OwnAiSettings settings, bool keepKey, CancellationToken cancellationToken);

    /// <returns><c>false</c>, wenn das Konto keinen eigenen Zugang hatte.</returns>
    Task<bool> DeleteAsync(Guid userId, CancellationToken cancellationToken);
}
