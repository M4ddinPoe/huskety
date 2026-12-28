using System.Net.Http;
using System.Net.Sockets;
using Huskety.Server.Application.Outbound;

namespace Huskety.Server.Infrastructure.Outbound;

/// <summary>
/// ConnectCallback des SocketsHttpHandler: prueft das Ziel erst nach der Namensaufloesung und verbindet nur mit den
/// geprueften Adressen. So greift die Sperre auch bei DNS-Rebinding.
/// </summary>
internal sealed class OutboundConnector(OutboundGuard guard)
{
    public SocketsHttpHandler CreateHandler() => new()
    {
        AllowAutoRedirect = false,
        // Ein Proxy aus der Umgebung wuerde die Pruefung umgehen: verbunden wuerde dann mit dem Proxy.
        UseProxy = false,
        ConnectTimeout = OutboundHttp.Timeout,
        ConnectCallback = ConnectAsync,
    };

    public async ValueTask<Stream> ConnectAsync(SocketsHttpConnectionContext context, CancellationToken cancellationToken)
    {
        var endPoint = context.DnsEndPoint;
        var addresses = await guard.ResolveAsync(endPoint.Host, cancellationToken).ConfigureAwait(false);
        var socket = new Socket(SocketType.Stream, ProtocolType.Tcp) { NoDelay = true };
        try
        {
            await socket.ConnectAsync(addresses, endPoint.Port, cancellationToken).ConfigureAwait(false);
            return new NetworkStream(socket, ownsSocket: true);
        }
        catch
        {
            socket.Dispose();
            throw;
        }
    }
}
