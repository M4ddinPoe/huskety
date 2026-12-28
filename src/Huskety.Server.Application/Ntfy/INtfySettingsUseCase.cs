using Huskety.Contracts;
using Huskety.Server.Application.Todos;

namespace Huskety.Server.Application.Ntfy;

/// <summary>ntfy-Anbindung des eigenen Kontos unter /api/v1/account/ntfy.</summary>
public interface INtfySettingsUseCase
{
    Task<TodoResult<NtfySettingsResponse>> GetAsync(Guid userId, CancellationToken cancellationToken);

    /// <summary>Legt die Anbindung an oder ersetzt sie. Zum Token siehe <see cref="NtfySettingsRequest"/>.</summary>
    Task<TodoResult<NtfySettingsResponse>> PutAsync(Guid userId, NtfySettingsRequest request, CancellationToken cancellationToken);

    /// <summary><c>NotFound</c>, wenn es keine Anbindung gab.</summary>
    Task<TodoOutcome> DeleteAsync(Guid userId, CancellationToken cancellationToken);

    /// <summary>Sendet eine Testnachricht und merkt sich das Ergebnis als <c>lastError</c>.</summary>
    Task<NtfyTestOutcome> TestAsync(Guid userId, NtfyText text, CancellationToken cancellationToken);
}
