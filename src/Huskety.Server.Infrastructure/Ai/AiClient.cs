using System.Net;
using System.Net.Http.Headers;
using Huskety.Server.Application.Abstractions;
using Huskety.Server.Application.Ai;
using Huskety.Server.Application.Outbound;
using Microsoft.Extensions.Logging;

namespace Huskety.Server.Infrastructure.Ai;

/// <summary>
/// OpenAI-kompatibler Anbieter ueber den HttpClient <see cref="OutboundHttp.ClientName"/>. Geloggt werden nur Status,
/// Dauer und Fehlerart, nie Adresse, Schluessel oder Antwortinhalt.
/// </summary>
internal sealed partial class AiClient(IHttpClientFactory factory, TimeProvider time, ILogger<AiClient> logger) : IAiClient
{
    public async Task<AiCheckResult> ListModelsAsync(Uri baseUrl, string? apiKey, CancellationToken cancellationToken)
    {
        var started = time.GetTimestamp();
        try
        {
            using var request = new HttpRequestMessage(HttpMethod.Get, ModelsUrl(baseUrl));
            Authorize(request, apiKey);
            using var response = await factory.CreateClient(OutboundHttp.ClientName)
                .SendAsync(request, HttpCompletionOption.ResponseHeadersRead, cancellationToken);
            return Evaluate(response.StatusCode, Elapsed(started));
        }
        catch (OutboundBlockedException)
        {
            LogBlocked(logger);
            return AiCheckResult.Blocked;
        }
        catch (Exception exception) when (exception is HttpRequestException
            || (exception is TaskCanceledException && !cancellationToken.IsCancellationRequested))
        {
            LogUnreachable(logger, exception.GetType().Name, Elapsed(started));
            return AiCheckResult.Unreachable;
        }
    }

    public async Task<AiChatResult> CompleteWithImageAsync(AiImagePrompt prompt, AiProvider provider, CancellationToken cancellationToken)
    {
        var started = time.GetTimestamp();
        try
        {
            return await SendChatAsync(prompt, provider, started, cancellationToken);
        }
        catch (OutboundBlockedException)
        {
            LogBlocked(logger);
            return AiChatResult.Failed(AiCheckResult.Blocked);
        }
        catch (Exception exception) when (exception is HttpRequestException or IOException
            || (exception is TaskCanceledException && !cancellationToken.IsCancellationRequested))
        {
            // Auch ein Abbruch beim Lesen der Antwort (IOException) ist "nicht erreichbar", kein Serverfehler.
            LogUnreachable(logger, exception.GetType().Name, Elapsed(started));
            return AiChatResult.Failed(AiCheckResult.Unreachable);
        }
    }

    /// <summary>Haengt <c>/models</c> an den Pfad der Basis-URL an, egal ob sie mit <c>/</c> endet.</summary>
    internal static Uri ModelsUrl(Uri baseUrl) =>
        new UriBuilder(baseUrl) { Path = baseUrl.AbsolutePath.TrimEnd('/') + "/models" }.Uri;

    private async Task<AiChatResult> SendChatAsync(
        AiImagePrompt prompt, AiProvider provider, long started, CancellationToken cancellationToken)
    {
        using var request = new HttpRequestMessage(HttpMethod.Post, AiChatMessages.CompletionsUrl(provider.BaseUrl))
        {
            Content = AiChatMessages.Body(provider.Model, prompt),
        };
        Authorize(request, provider.ApiKey);
        using var response = await factory.CreateClient(OutboundHttp.ClientName)
            .SendAsync(request, HttpCompletionOption.ResponseHeadersRead, cancellationToken);
        var status = Evaluate(response.StatusCode, Elapsed(started));
        if (status != AiCheckResult.Succeeded)
        {
            return AiChatResult.Failed(status);
        }

        return await AiChatMessages.ContentAsync(response.Content, cancellationToken) is { } content
            ? AiChatResult.Answered(content)
            : Malformed();
    }

    private static void Authorize(HttpRequestMessage request, string? apiKey)
    {
        if (apiKey is not null)
        {
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", apiKey);
        }
    }

    private AiChatResult Malformed()
    {
        LogMalformed(logger);
        return AiChatResult.Failed(AiCheckResult.Unreachable);
    }

    private long Elapsed(long started) => (long)time.GetElapsedTime(started).TotalMilliseconds;

    private AiCheckResult Evaluate(HttpStatusCode status, long milliseconds)
    {
        LogAnswered(logger, (int)status, milliseconds);
        if ((int)status is >= 200 and < 300)
        {
            return AiCheckResult.Succeeded;
        }

        return status is HttpStatusCode.Unauthorized or HttpStatusCode.Forbidden
            ? AiCheckResult.Unauthorized
            : AiCheckResult.Unreachable;
    }

    [LoggerMessage(Level = LogLevel.Information, Message = "KI: Antwort mit Status {Status} nach {DurationMs} ms")]
    private static partial void LogAnswered(ILogger logger, int status, long durationMs);

    [LoggerMessage(Level = LogLevel.Warning, Message = "KI: Antwort hat nicht das Format einer Chat Completion")]
    private static partial void LogMalformed(ILogger logger);

    [LoggerMessage(Level = LogLevel.Warning, Message = "KI: Ziel ist gesperrt")]
    private static partial void LogBlocked(ILogger logger);

    [LoggerMessage(Level = LogLevel.Warning, Message = "KI: nicht erreichbar ({ErrorKind}) nach {DurationMs} ms")]
    private static partial void LogUnreachable(ILogger logger, string errorKind, long durationMs);
}
