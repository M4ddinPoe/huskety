using Huskety.App.Application.Abstractions;
using Huskety.Contracts;
using Huskety.Contracts.Export;

namespace Huskety.App.Infrastructure.Account;

internal sealed partial class HttpAccountApi : IExportApi
{
    public Task<ApiResult<HusketyExport>> ExportAsync(Uri server, string token, CancellationToken cancellationToken) =>
        SendAsync<HusketyExport>(server, HttpMethod.Get, ApiRoutes.Export, token, null, cancellationToken);
}
