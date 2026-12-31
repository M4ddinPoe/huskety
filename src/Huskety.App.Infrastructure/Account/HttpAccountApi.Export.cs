using System.Net.Http.Headers;
using Huskety.App.Application.Abstractions;
using Huskety.Contracts;
using Huskety.Contracts.Export;

namespace Huskety.App.Infrastructure.Account;

internal sealed partial class HttpAccountApi : IExportApi
{
    public async Task<ApiResult<ExportDownload>> ExportAsync(Uri server, string token, CancellationToken cancellationToken)
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, new Uri(server, ApiRoutes.Export));
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        try
        {
            using var response = await http.SendAsync(request, cancellationToken);
            if (!response.IsSuccessStatusCode)
            {
                var failed = await ReadFailureAsync<HusketyExport>(response, isImport: false, cancellationToken);
                return new ApiResult<ExportDownload>(null, failed.Failure, failed.RetryAfter);
            }

            var read = await ReadSuccessAsync<HusketyExport>(response, cancellationToken);
            return read.Value is { } export
                ? new ApiResult<ExportDownload>(new ExportDownload(export, FileNameOf(response)), ApiFailure.None)
                : new ApiResult<ExportDownload>(null, read.Failure, read.RetryAfter);
        }
        catch (Exception exception) when (IsNetworkFailure(exception, cancellationToken))
        {
            return new ApiResult<ExportDownload>(null, ApiFailure.Network);
        }
    }

    private static string? FileNameOf(HttpResponseMessage response) =>
        (response.Content.Headers.ContentDisposition?.FileName ?? response.Content.Headers.ContentDisposition?.FileNameStar)?.Trim('"');
}
