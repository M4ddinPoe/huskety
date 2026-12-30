using System.Net.Http.Headers;
using Huskety.App.Application.Abstractions;
using Huskety.Contracts;

namespace Huskety.App.Infrastructure.Account;

internal sealed partial class HttpAccountApi : IScanApi
{
    /// <summary>Name des Formularfelds, wie ihn der Server erwartet (US-603a).</summary>
    internal const string ScanImageField = "image";

    /// <summary>Das Bild geht nur im Speicher an den Server; eine Datei legt der Client nicht an.</summary>
    public Task<ApiResult<ScanResponse>> ScanAsync(Uri server, string token, byte[] image, CancellationToken cancellationToken)
    {
        var content = new ByteArrayContent(image);
        content.Headers.ContentType = new MediaTypeHeaderValue("image/jpeg");
        var form = new MultipartFormDataContent { { content, ScanImageField, "scan.jpg" } };
        return SendAsync<ScanResponse>(server, HttpMethod.Post, ApiRoutes.Scan, token, form, cancellationToken);
    }
}
