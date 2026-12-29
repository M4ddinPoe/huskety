using Huskety.Contracts;

namespace Huskety.App.Application.Abstractions;

/// <summary>Die ntfy-Endpunkte des Kontos unter /api/v1/account/ntfy. Fehler kommen als <see cref="ApiResult{T}"/>, nie als Ausnahme.</summary>
public interface INtfyApi
{
    /// <summary>Liest die Anbindung; <see cref="ApiFailure.NotFound"/>, wenn keine gespeichert ist.</summary>
    Task<ApiResult<NtfySettingsResponse>> GetNtfyAsync(Uri server, string token, CancellationToken cancellationToken);

    Task<ApiResult<NtfySettingsResponse>> PutNtfyAsync(
        Uri server, string token, NtfySettingsRequest request, CancellationToken cancellationToken);

    Task<ApiResult<bool>> DeleteNtfyAsync(Uri server, string token, CancellationToken cancellationToken);

    /// <summary>Laesst den Server eine Testnachricht an die gespeicherte Anbindung senden.</summary>
    Task<ApiResult<bool>> TestNtfyAsync(Uri server, string token, CancellationToken cancellationToken);
}
