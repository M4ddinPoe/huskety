using Huskety.Domain.Ai;

namespace Huskety.Server.Application.Abstractions;

/// <summary>Speichert den KI-Anbieter des Admins (eine Zeile je Server).</summary>
public interface IAiSettingsStore
{
    Task<AiSettings?> FindAsync(CancellationToken cancellationToken);

    /// <summary>Legt an oder ersetzt. Mit <paramref name="keepKey"/> bleibt ein gespeicherter Schluessel unveraendert.</summary>
    Task UpsertAsync(AiSettings settings, bool keepKey, CancellationToken cancellationToken);

    Task RemoveKeyAsync(CancellationToken cancellationToken);
}
