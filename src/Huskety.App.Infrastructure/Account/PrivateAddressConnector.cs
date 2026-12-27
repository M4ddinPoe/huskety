using System.Net;
using System.Net.Http;
using System.Net.Sockets;
using Huskety.App.Application.Account;

namespace Huskety.App.Infrastructure.Account;

/// <summary>
/// Baut die Verbindung des <see cref="SocketsHttpHandler"/> selbst auf. Bei HTTP (ohne TLS) wird der Name genau
/// einmal aufgeloest, jede Adresse muss privat sein, und es wird nur zu diesen Adressen verbunden. So kann eine
/// zweite, abweichende Antwort der Namensaufloesung (DNS-Rebinding) Token und Passwort nicht an einen oeffentlichen
/// Rechner leiten. Bei HTTPS genuegt die Pruefung des Zertifikats.
/// </summary>
internal static class PrivateAddressConnector
{
    public static async ValueTask<Stream> ConnectAsync(SocketsHttpConnectionContext context, CancellationToken cancellationToken)
    {
        var endpoint = context.DnsEndPoint;
        var plain = context.InitialRequestMessage?.RequestUri?.Scheme == Uri.UriSchemeHttp;
        var addresses = await ResolveAsync(endpoint.Host, cancellationToken);
        if (plain && (addresses.Length == 0 || !addresses.All(PrivateNetworks.IsPrivate)))
        {
            throw new HttpRequestException("HTTP ist nur zu privaten Adressen erlaubt.");
        }

        var socket = new Socket(SocketType.Stream, ProtocolType.Tcp) { NoDelay = true };
        try
        {
            await socket.ConnectAsync(addresses, endpoint.Port, cancellationToken);
            return new NetworkStream(socket, ownsSocket: true);
        }
        catch
        {
            socket.Dispose();
            throw;
        }
    }

    private static async Task<IPAddress[]> ResolveAsync(string host, CancellationToken cancellationToken)
    {
        if (IPAddress.TryParse(host.Trim('[', ']'), out var literal))
        {
            return [literal];
        }

        try
        {
            return await Dns.GetHostAddressesAsync(host, cancellationToken);
        }
        catch (SocketException exception)
        {
            throw new HttpRequestException("Der Servername ist nicht aufloesbar.", exception);
        }
    }
}
