using Huskety.Contracts.Export;

namespace Huskety.App.Application.Abstractions;

/// <summary>Der Endpunkt GET /api/v1/export (US-701a). Fehler kommen als <see cref="ApiResult{T}"/>, nie als Ausnahme.</summary>
public interface IExportApi
{
    /// <summary>Laedt den Export des angemeldeten Kontos; ein Abbruch ueber das Token wird weitergereicht.</summary>
    Task<ApiResult<ExportDownload>> ExportAsync(Uri server, string token, CancellationToken cancellationToken);
}
