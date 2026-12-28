using Huskety.Domain.Accounts;

namespace Huskety.Server.Application.Abstractions;

/// <summary>Speicher fuer die ntfy-Anbindung, hoechstens ein Eintrag je Konto.</summary>
public interface INtfySettingsStore
{
    /// <summary>Liest die Anbindung des Kontos, ohne sie fuer Aenderungen zu verfolgen.</summary>
    Task<NtfySettings?> FindAsync(Guid userId, CancellationToken cancellationToken);

    /// <summary>Legt die Anbindung an oder ersetzt sie, auch wenn zwei Anfragen gleichzeitig anlegen.</summary>
    Task UpsertAsync(NtfySettings settings, CancellationToken cancellationToken);

    /// <summary><c>false</c>, wenn das Konto keine Anbindung hatte.</summary>
    Task<bool> DeleteAsync(Guid userId, CancellationToken cancellationToken);

    /// <summary>Setzt den letzten Fehler (Problem-Type) oder loescht ihn mit <c>null</c>, ohne andere Felder anzufassen.</summary>
    Task RecordErrorAsync(Guid userId, string? problemType, CancellationToken cancellationToken);
}
