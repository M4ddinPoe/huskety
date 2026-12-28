using System.Net.Http;
using Huskety.Server.Application.Outbound;

namespace Huskety.Server.Infrastructure.Outbound;

/// <summary>
/// Der SocketsHttpHandler verpackt Fehler aus dem ConnectCallback in eine <see cref="HttpRequestException"/>.
/// Damit Aufrufer eine gesperrte Adresse eindeutig erkennen, wird die <see cref="OutboundBlockedException"/>
/// wieder ausgepackt.
/// </summary>
internal sealed class OutboundBlockedHandler : DelegatingHandler
{
    protected override async Task<HttpResponseMessage> SendAsync(
        HttpRequestMessage request, CancellationToken cancellationToken)
    {
        try
        {
            return await base.SendAsync(request, cancellationToken).ConfigureAwait(false);
        }
        catch (HttpRequestException exception) when (FindBlocked(exception) is { } blocked)
        {
            throw new OutboundBlockedException(blocked.Message, exception);
        }
    }

    private static OutboundBlockedException? FindBlocked(Exception exception)
    {
        for (var current = exception.InnerException; current is not null; current = current.InnerException)
        {
            if (current is OutboundBlockedException blocked)
            {
                return blocked;
            }
        }

        return null;
    }
}
