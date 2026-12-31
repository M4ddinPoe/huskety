using System.Net.Http.Headers;
using Huskety.App.Application.Abstractions;
using Huskety.Contracts;
using Huskety.Contracts.Export;

namespace Huskety.App.Infrastructure.Account;

internal sealed partial class HttpAccountApi : IImportApi
{
    public Task<ApiResult<ImportResponse>> ImportAsync(
        Uri server, string token, ReadOnlyMemory<byte> file, CancellationToken cancellationToken)
    {
        // Die Datei geht unveraendert an den Server; er prueft sie vollstaendig (US-702a).
        var content = new ReadOnlyMemoryContent(file);
        content.Headers.ContentType = new MediaTypeHeaderValue("application/json");
        // Ein Zeitlimit bleibt ein Timeout: der Server kann den Import schon gespeichert haben, "nicht erreichbar" waere falsch.
        return SendCoreAsync<ImportResponse>(server, HttpMethod.Post, ApiRoutes.Import, token, content, cancellationToken);
    }
}
