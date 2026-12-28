using Huskety.Contracts;

namespace Huskety.App.Application.Abstractions;

/// <summary>Die Abgleich-Endpunkte des Servers. Fehler kommen als <see cref="ApiResult{T}"/>, nie als Ausnahme.</summary>
public interface ISyncApi
{
    Task<ApiResult<PushResponse>> PushAsync(Uri server, string token, PushRequest request, CancellationToken cancellationToken);

    /// <summary>Holt Aenderungen nach <paramref name="cursor"/>, hoechstens eine Seite.</summary>
    Task<ApiResult<PullResponse>> PullAsync(Uri server, string token, long cursor, CancellationToken cancellationToken);
}
