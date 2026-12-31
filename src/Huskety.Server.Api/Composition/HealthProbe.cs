using System.Net;
using Huskety.Server.Api.Endpoints;

namespace Huskety.Server.Api.Composition;

/// <summary>
/// <c>dotnet Huskety.Server.Api.dll --health-check</c> fuer den Docker-<c>HEALTHCHECK</c>, ohne curl im Image.
/// Fragt <c>/health</c> des laufenden Servers ab und startet selbst keinen Server.
/// </summary>
internal static class HealthProbe
{
    public const string Argument = "--health-check";

    public static readonly Uri DefaultAddress = new($"http://127.0.0.1:8080{HealthEndpoints.Route}");

    private static readonly TimeSpan _timeout = TimeSpan.FromSeconds(10);

    public static bool IsRequested(IEnumerable<string> args) => args.Contains(Argument, StringComparer.Ordinal);

    /// <returns>0, wenn der Server mit 200 antwortet, sonst 1.</returns>
    public static async Task<int> RunAsync(Uri address)
    {
        // Bewusst nicht der HttpClient "outbound": Der sperrt Loopback, und hier geht es nur an den eigenen Server.
        using var client = new HttpClient(new SocketsHttpHandler { UseProxy = false, AllowAutoRedirect = false })
        {
            Timeout = _timeout,
        };
        try
        {
            using var response = await client.GetAsync(address);
            return response.StatusCode == HttpStatusCode.OK ? 0 : 1;
        }
        catch (Exception exception) when (exception is HttpRequestException or TaskCanceledException)
        {
            return 1;
        }
    }
}
