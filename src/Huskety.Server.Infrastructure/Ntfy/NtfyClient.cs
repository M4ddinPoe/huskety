using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using Huskety.Server.Application.Abstractions;
using Huskety.Server.Application.Ntfy;
using Huskety.Server.Application.Outbound;
using Microsoft.Extensions.Logging;

namespace Huskety.Server.Infrastructure.Ntfy;

/// <summary>
/// Veroeffentlicht per JSON an die Adresse des ntfy-Servers (so bleiben Umlaute in Titel und Text erhalten).
/// Laeuft ueber den HttpClient <see cref="OutboundHttp.ClientName"/>. Geloggt werden nur Status und Fehlerart,
/// nie Adresse, Thema, Token oder Inhalt.
/// </summary>
internal sealed partial class NtfyClient(IHttpClientFactory factory, ILogger<NtfyClient> logger) : INtfyClient
{
    public async Task<NtfySendResult> SendAsync(NtfyMessage message, CancellationToken cancellationToken)
    {
        try
        {
            using var request = CreateRequest(message);
            using var response = await factory.CreateClient(OutboundHttp.ClientName).SendAsync(request, cancellationToken);
            return Evaluate(response.StatusCode);
        }
        catch (OutboundBlockedException)
        {
            LogBlocked(logger);
            return NtfySendResult.Blocked;
        }
        catch (Exception exception) when (exception is HttpRequestException
            || (exception is TaskCanceledException && !cancellationToken.IsCancellationRequested))
        {
            LogUnreachable(logger, exception.GetType().Name);
            return NtfySendResult.Unreachable;
        }
    }

    private static HttpRequestMessage CreateRequest(NtfyMessage message)
    {
        var request = new HttpRequestMessage(HttpMethod.Post, message.ServerUrl)
        {
            Content = JsonContent.Create(new NtfyPublish(message.Topic, message.Title, message.Body)),
        };
        if (message.Token is { } token)
        {
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        }

        return request;
    }

    private NtfySendResult Evaluate(HttpStatusCode status)
    {
        if ((int)status is >= 200 and < 300)
        {
            return NtfySendResult.Sent;
        }

        LogRejected(logger, (int)status);
        return status is HttpStatusCode.Unauthorized or HttpStatusCode.Forbidden
            ? NtfySendResult.Unauthorized
            : NtfySendResult.Unreachable;
    }

    [LoggerMessage(Level = LogLevel.Warning, Message = "ntfy: Ziel ist gesperrt")]
    private static partial void LogBlocked(ILogger logger);

    [LoggerMessage(Level = LogLevel.Warning, Message = "ntfy: nicht erreichbar ({ErrorKind})")]
    private static partial void LogUnreachable(ILogger logger, string errorKind);

    [LoggerMessage(Level = LogLevel.Warning, Message = "ntfy: Nachricht abgelehnt mit Status {Status}")]
    private static partial void LogRejected(ILogger logger, int status);
}
