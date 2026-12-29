using Huskety.App.Application.Abstractions;
using Huskety.Contracts;

namespace Huskety.App.Infrastructure.Account;

internal sealed partial class HttpAccountApi
{
    public Task<ApiResult<NtfySettingsResponse>> GetNtfyAsync(Uri server, string token, CancellationToken cancellationToken) =>
        SendAsync<NtfySettingsResponse>(server, HttpMethod.Get, ApiRoutes.AccountNtfy, token, null, cancellationToken);

    public Task<ApiResult<NtfySettingsResponse>> PutNtfyAsync(
        Uri server, string token, NtfySettingsRequest request, CancellationToken cancellationToken) =>
        SendAsync<NtfySettingsResponse>(server, HttpMethod.Put, ApiRoutes.AccountNtfy, token, request, cancellationToken);

    public Task<ApiResult<bool>> DeleteNtfyAsync(Uri server, string token, CancellationToken cancellationToken) =>
        SendEmptyAsync(server, HttpMethod.Delete, ApiRoutes.AccountNtfy, token, null, cancellationToken);

    public Task<ApiResult<bool>> TestNtfyAsync(Uri server, string token, CancellationToken cancellationToken) =>
        SendEmptyAsync(server, HttpMethod.Post, ApiRoutes.AccountNtfyTest, token, null, cancellationToken);
}
