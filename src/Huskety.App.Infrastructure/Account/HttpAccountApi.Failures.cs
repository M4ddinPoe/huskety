using System.Net;
using System.Text.Json;
using Huskety.App.Application.Abstractions;
using Huskety.Contracts;

namespace Huskety.App.Infrastructure.Account;

internal sealed partial class HttpAccountApi
{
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
