namespace Huskety.Server.Application.Outbound;

/// <summary>Gemeinsamer HttpClient fuer alle ausgehenden Aufrufe (KI, ntfy).</summary>
public static class OutboundHttp
{
    /// <summary>Name fuer <c>IHttpClientFactory.CreateClient</c>. Andere Clients fuer ausgehende Aufrufe gibt es nicht.</summary>
    public const string ClientName = "outbound";

    /// <summary>Zeitlimit je Aufruf.</summary>
    public static readonly TimeSpan Timeout = TimeSpan.FromSeconds(60);
}
