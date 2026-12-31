using Huskety.Contracts.Export;

namespace Huskety.App.Application.Abstractions;

/// <summary>Der Endpunkt POST /api/v1/import (US-702a). Fehler kommen als <see cref="ApiResult{T}"/>, nie als Ausnahme.</summary>
public interface IImportApi
{
    /// <summary>
    /// Sendet die Exportdatei unveraendert als <c>application/json</c> in das angemeldete Konto; ein Abbruch ueber das Token wird
    /// weitergereicht.
    /// </summary>
    Task<ApiResult<ImportResponse>> ImportAsync(Uri server, string token, ReadOnlyMemory<byte> file, CancellationToken cancellationToken);
}
