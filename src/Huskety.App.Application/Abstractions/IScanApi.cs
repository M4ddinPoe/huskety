using Huskety.Contracts;

namespace Huskety.App.Application.Abstractions;

/// <summary>Der Endpunkt POST /api/v1/scan (US-603a). Fehler kommen als <see cref="ApiResult{T}"/>, nie als Ausnahme.</summary>
public interface IScanApi
{
    /// <summary>Sendet das vorbereitete JPEG als <c>multipart/form-data</c>; ein Abbruch ueber das Token wird weitergereicht.</summary>
    Task<ApiResult<ScanResponse>> ScanAsync(Uri server, string token, byte[] image, CancellationToken cancellationToken);
}
