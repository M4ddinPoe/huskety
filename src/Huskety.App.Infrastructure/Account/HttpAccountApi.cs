using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Huskety.App.Application.Abstractions;
using Huskety.Contracts;

namespace Huskety.App.Infrastructure.Account;

/// <summary>REST-Client fuer die Konto-Endpunkte. Fehler werden anhand von Status und Problem-<c>type</c> uebersetzt, nie anhand des Textes.</summary>
internal sealed partial class HttpAccountApi(HttpClient http) : IAccountApi, ISyncApi, INoteVersionApi, INtfyApi
{
    private const int _pullPageSize = 500;

    public async Task<ApiResult<IReadOnlyList<NoteVersionResponse>>> ListNoteVersionsAsync(
        Uri server, string token, Guid taskId, CancellationToken cancellationToken)
    {
        var result = await SendAsync<List<NoteVersionResponse>>(
            server, HttpMethod.Get, NoteVersionsPath(taskId), token, null, cancellationToken);
        return new ApiResult<IReadOnlyList<NoteVersionResponse>>(result.Value, result.Failure, result.RetryAfter);
    }

    public Task<ApiResult<bool>> RestoreNoteVersionAsync(
        Uri server, string token, Guid taskId, Guid versionId, CancellationToken cancellationToken) =>
        SendEmptyAsync(
            server, HttpMethod.Post, NoteVersionsPath(taskId) + "/" + versionId.ToString("D") + "/restore", token, null, cancellationToken);

    private static string NoteVersionsPath(Guid taskId) => ApiRoutes.Tasks + "/" + taskId.ToString("D") + "/note-versions";

    public Task<ApiResult<PushResponse>> PushAsync(Uri server, string token, PushRequest request, CancellationToken cancellationToken) =>
        SendAsync<PushResponse>(server, HttpMethod.Post, ApiRoutes.SyncPush, token, request, cancellationToken);

    public Task<ApiResult<PullResponse>> PullAsync(Uri server, string token, long cursor, CancellationToken cancellationToken) =>
        SendAsync<PullResponse>(
            server, HttpMethod.Get, $"{ApiRoutes.SyncPull}?cursor={cursor}&limit={_pullPageSize}", token, null, cancellationToken);

    public Task<ApiResult<InfoResponse>> GetInfoAsync(Uri server, CancellationToken cancellationToken) =>
        SendAsync<InfoResponse>(server, HttpMethod.Get, ApiRoutes.Info, null, null, cancellationToken);

    public Task<ApiResult<LoginResponse>> LoginAsync(Uri server, LoginRequest request, CancellationToken cancellationToken) =>
        SendAsync<LoginResponse>(server, HttpMethod.Post, ApiRoutes.Login, null, request, cancellationToken);

    public Task<ApiResult<bool>> LogoutAsync(Uri server, string token, CancellationToken cancellationToken) =>
        SendEmptyAsync(server, HttpMethod.Post, ApiRoutes.Logout, token, null, cancellationToken);

    public Task<ApiResult<bool>> ChangePasswordAsync(
        Uri server, string token, ChangePasswordRequest request, CancellationToken cancellationToken) =>
        SendEmptyAsync(server, HttpMethod.Post, ApiRoutes.ChangePassword, token, request, cancellationToken);

    public async Task<ApiResult<IReadOnlyList<SessionResponse>>> ListSessionsAsync(
        Uri server, string token, CancellationToken cancellationToken)
    {
        var result = await SendAsync<List<SessionResponse>>(server, HttpMethod.Get, ApiRoutes.Sessions, token, null, cancellationToken);
        return new ApiResult<IReadOnlyList<SessionResponse>>(result.Value, result.Failure, result.RetryAfter);
    }

    public Task<ApiResult<bool>> EndSessionAsync(Uri server, string token, Guid sessionId, CancellationToken cancellationToken) =>
        SendEmptyAsync(server, HttpMethod.Delete, ApiRoutes.Sessions + "/" + sessionId.ToString("D"), token, null, cancellationToken);

    public async Task<ApiResult<IReadOnlyList<AccessTokenResponse>>> ListAccessTokensAsync(
        Uri server, string token, CancellationToken cancellationToken)
    {
        var result = await SendAsync<List<AccessTokenResponse>>(
            server, HttpMethod.Get, ApiRoutes.AccessTokens, token, null, cancellationToken);
        return new ApiResult<IReadOnlyList<AccessTokenResponse>>(result.Value, result.Failure, result.RetryAfter);
    }

    public Task<ApiResult<CreatedAccessTokenResponse>> CreateAccessTokenAsync(
        Uri server, string token, CreateAccessTokenRequest request, CancellationToken cancellationToken) =>
        SendAsync<CreatedAccessTokenResponse>(server, HttpMethod.Post, ApiRoutes.AccessTokens, token, request, cancellationToken);

    public Task<ApiResult<bool>> RevokeAccessTokenAsync(Uri server, string token, Guid id, CancellationToken cancellationToken) =>
        SendEmptyAsync(server, HttpMethod.Delete, ApiRoutes.AccessTokens + "/" + id.ToString("D"), token, null, cancellationToken);

    private async Task<ApiResult<bool>> SendEmptyAsync(
        Uri server, HttpMethod method, string path, string? token, object? body, CancellationToken cancellationToken)
    {
        var result = await SendAsync<object>(server, method, path, token, body, cancellationToken);
        return new ApiResult<bool>(result.IsSuccess, result.Failure, result.RetryAfter);
    }

    private async Task<ApiResult<T>> SendAsync<T>(
        Uri server, HttpMethod method, string path, string? token, object? body, CancellationToken cancellationToken)
    {
        var result = await SendCoreAsync<T>(server, method, path, token, body, cancellationToken);
        return result.Failure == ApiFailure.Timeout ? new ApiResult<T>(default, ApiFailure.Network) : result;
    }

    /// <summary>Meldet ein Zeitlimit als <see cref="ApiFailure.Timeout"/>: der Server kann die Anfrage schon verarbeitet haben.</summary>
    private async Task<ApiResult<T>> SendCoreAsync<T>(
        Uri server, HttpMethod method, string path, string? token, object? body, CancellationToken cancellationToken)
    {
        using var request = new HttpRequestMessage(method, new Uri(server, path));
        if (token is not null)
        {
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        }

        request.Content = body switch
        {
            null => null,
            HttpContent content => content,
            _ => JsonContent.Create(body, body.GetType(), options: JsonSerializerOptions.Web),
        };

        try
        {
            using var response = await http.SendAsync(request, cancellationToken);
            return response.IsSuccessStatusCode
                ? await ReadSuccessAsync<T>(response, cancellationToken)
                : await ReadFailureAsync<T>(response, path == ApiRoutes.Import, cancellationToken);
        }
        catch (Exception exception) when (IsNetworkFailure(exception, cancellationToken))
        {
            return new ApiResult<T>(default, exception is HttpRequestException ? ApiFailure.Network : ApiFailure.Timeout);
        }
    }

    /// <summary>Ein Zeitlimit des HttpClient zaehlt als Netzfehler, ein vom Aufrufer angeforderter Abbruch nicht: er wird weitergereicht.</summary>
    private static bool IsNetworkFailure(Exception exception, CancellationToken cancellationToken) =>
        exception is HttpRequestException
        || (exception is TaskCanceledException && !cancellationToken.IsCancellationRequested);

    /// <summary>
    /// Die leeren Endpunkte (<c>T = object</c>) brauchen keinen Koerper. Alle anderen muessen gueltiges JSON liefern;
    /// 204 oder ein kaputter Koerper ist ein Fehler des Servers (<see cref="ApiFailure.Other"/>), kein Netzfehler.
    /// </summary>
    private static async Task<ApiResult<T>> ReadSuccessAsync<T>(HttpResponseMessage response, CancellationToken cancellationToken)
    {
        if (typeof(T) == typeof(object))
        {
            return new ApiResult<T>(default, ApiFailure.None);
        }

        try
        {
            var value = response.StatusCode == HttpStatusCode.NoContent
                ? default
                : await response.Content.ReadFromJsonAsync<T>(JsonSerializerOptions.Web, cancellationToken);
            return value is null ? new ApiResult<T>(default, ApiFailure.Other) : new ApiResult<T>(value, ApiFailure.None);
        }
        catch (Exception exception) when (exception is JsonException or NotSupportedException)
        {
            return new ApiResult<T>(default, ApiFailure.Other);
        }
    }

    /// <summary>Ein 413 ohne Problem-Type heisst nur beim Import "Datei zu gross"; bei jedem anderen Aufruf ist es ein anderer Fehler.</summary>
    private static async Task<ApiResult<T>> ReadFailureAsync<T>(
        HttpResponseMessage response, bool isImport, CancellationToken cancellationToken)
    {
        var type = await ProblemTypeAsync(response, cancellationToken);
        var failure = (response.StatusCode, type) switch
        {
            (_, ProblemTypes.OutboundBlocked) => ApiFailure.OutboundBlocked,
            (_, ProblemTypes.NtfyUnauthorized) => ApiFailure.NtfyUnauthorized,
            (_, ProblemTypes.NtfyUnreachable) => ApiFailure.NtfyUnreachable,
            (_, ProblemTypes.OwnAiDisabled) => ApiFailure.OwnAiDisabled,
            (_, ProblemTypes.AiUnauthorized) => ApiFailure.AiUnauthorized,
            (_, ProblemTypes.AiUnreachable) => ApiFailure.AiUnreachable,
            (_, ProblemTypes.AiNotConfigured) => ApiFailure.AiNotConfigured,
            (_, ProblemTypes.ImageTooLarge) => ApiFailure.ImageTooLarge,
            (_, ProblemTypes.UnsupportedImage) => ApiFailure.UnsupportedImage,
            (_, ProblemTypes.ScanLimit) => ApiFailure.ScanLimit,
            (_, ProblemTypes.ImportInvalid) => ApiFailure.ImportInvalid,
            (_, ProblemTypes.ImportVersion) => ApiFailure.ImportVersion,
            (_, ProblemTypes.ImportTooLarge) => ApiFailure.ImportTooLarge,
            (HttpStatusCode.RequestEntityTooLarge, _) when isImport => ApiFailure.ImportTooLarge,
            (_, ProblemTypes.LoginLocked) or (HttpStatusCode.TooManyRequests, _) => ApiFailure.Locked,
            (_, ProblemTypes.InvalidCredentials) => ApiFailure.InvalidCredentials,
            (HttpStatusCode.Forbidden, ProblemTypes.PasswordChangeRequired) => ApiFailure.PasswordChangeRequired,
            (HttpStatusCode.Unauthorized, _) => ApiFailure.Unauthorized,
            (HttpStatusCode.NotFound, _) => ApiFailure.NotFound,
            (HttpStatusCode.BadRequest, _) => ApiFailure.Validation,
            _ => ApiFailure.Other,
        };
        return new ApiResult<T>(default, failure, RetryAfter(response));
    }

    private static async Task<string?> ProblemTypeAsync(HttpResponseMessage response, CancellationToken cancellationToken)
    {
        try
        {
            using var document = await JsonDocument.ParseAsync(
                await response.Content.ReadAsStreamAsync(cancellationToken), cancellationToken: cancellationToken);
            return document.RootElement.ValueKind == JsonValueKind.Object
                && document.RootElement.TryGetProperty("type", out var type)
                && type.ValueKind == JsonValueKind.String
                    ? type.GetString()
                    : null;
        }
        catch (Exception exception) when (exception is JsonException or IOException or HttpRequestException)
        {
            return null;
        }
    }

    private static TimeSpan? RetryAfter(HttpResponseMessage response)
    {
        var seconds = response.Headers.RetryAfter?.Delta?.TotalSeconds;
        return seconds is { } value ? TimeSpan.FromSeconds(value) : null;
    }
}
