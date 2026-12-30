using Huskety.App.Application.Abstractions;
using Huskety.Contracts;

namespace Huskety.App.Infrastructure.Account;

internal sealed partial class HttpAccountApi : IAiApi
{
    public Task<ApiResult<AccountAiResponse>> GetAiAsync(Uri server, string token, CancellationToken cancellationToken) =>
        SendAsync<AccountAiResponse>(server, HttpMethod.Get, ApiRoutes.AccountAi, token, null, cancellationToken);

    public Task<ApiResult<AccountAiResponse>> PutAiAsync(
        Uri server, string token, AccountAiRequest request, CancellationToken cancellationToken) =>
        SendAsync<AccountAiResponse>(server, HttpMethod.Put, ApiRoutes.AccountAi, token, request, cancellationToken);

    public Task<ApiResult<bool>> DeleteAiAsync(Uri server, string token, CancellationToken cancellationToken) =>
        SendEmptyAsync(server, HttpMethod.Delete, ApiRoutes.AccountAi, token, null, cancellationToken);

    public Task<ApiResult<bool>> TestAiAsync(Uri server, string token, CancellationToken cancellationToken) =>
        SendEmptyAsync(server, HttpMethod.Post, ApiRoutes.AccountAiTest, token, null, cancellationToken);
}
