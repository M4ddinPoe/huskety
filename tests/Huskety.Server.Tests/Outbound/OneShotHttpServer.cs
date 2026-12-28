using System.Net;
using System.Net.Sockets;
using System.Text;

namespace Huskety.Server.Tests.Outbound;

/// <summary>Minimaler HTTP-Server auf 127.0.0.1: beantwortet genau eine Anfrage mit einer festen Antwort.</summary>
internal sealed class OneShotHttpServer : IAsyncDisposable
{
    private readonly TcpListener _listener = new(IPAddress.Loopback, 0);
    private readonly Task _serving;

    public OneShotHttpServer(string response)
    {
        _listener.Start();
        _serving = ServeAsync(response);
    }

    public Uri Address => new($"http://127.0.0.1:{((IPEndPoint)_listener.LocalEndpoint).Port}/");

    public async ValueTask DisposeAsync()
    {
        _listener.Stop();
        try
        {
            await _serving;
        }
        catch (Exception exception) when (exception is SocketException or ObjectDisposedException or IOException)
        {
            // Keine Anfrage angekommen oder Verbindung vom Client beendet: fuer die Tests ohne Bedeutung.
        }
    }

    private async Task ServeAsync(string response)
    {
        using var client = await _listener.AcceptTcpClientAsync();
        var stream = client.GetStream();
        var buffer = new byte[4096];
        var request = new StringBuilder();
        while (!request.ToString().Contains("\r\n\r\n", StringComparison.Ordinal))
        {
            var read = await stream.ReadAsync(buffer);
            if (read == 0)
            {
                return;
            }

            request.Append(Encoding.ASCII.GetString(buffer, 0, read));
        }

        await stream.WriteAsync(Encoding.ASCII.GetBytes(response));
    }
}
