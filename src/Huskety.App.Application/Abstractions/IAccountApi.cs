using Huskety.Contracts;

namespace Huskety.App.Application.Abstractions;

/// <summary>Die Konto-Endpunkte des Servers unter /api/v1. Fehler kommen als <see cref="ApiResult{T}"/>, nie als Ausnahme.</summary>
public interface IAccountApi
{
    Task<ApiResult<InfoResponse>> GetInfoAsync(Uri server, CancellationToken cancellationToken);

    Task<ApiResult<LoginResponse>> LoginAsync(Uri server, LoginRequest request, CancellationToken cancellationToken);

    Task<ApiResult<bool>> LogoutAsync(Uri server, string token, CancellationToken cancellationToken);

    Task<ApiResult<bool>> ChangePasswordAsync(
        Uri server, string token, ChangePasswordRequest request, CancellationToken cancellationToken);

    Task<ApiResult<IReadOnlyList<SessionResponse>>> ListSessionsAsync(
        Uri server, string token, CancellationToken cancellationToken);

    Task<ApiResult<bool>> EndSessionAsync(Uri server, string token, Guid sessionId, CancellationToken cancellationToken);

    Task<ApiResult<IReadOnlyList<AccessTokenResponse>>> ListAccessTokensAsync(
        Uri server, string token, CancellationToken cancellationToken);

    Task<ApiResult<CreatedAccessTokenResponse>> CreateAccessTokenAsync(
        Uri server, string token, CreateAccessTokenRequest request, CancellationToken cancellationToken);

    Task<ApiResult<bool>> RevokeAccessTokenAsync(Uri server, string token, Guid id, CancellationToken cancellationToken);
}
