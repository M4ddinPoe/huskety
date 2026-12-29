using System.Net;

namespace Huskety.Server.Application.Configuration;

/// <summary>Konfiguration des Servers aus den Umgebungsvariablen HUSKETY_*.</summary>
/// <param name="ConnectionString">HUSKETY_DB, Npgsql-Connection-String.</param>
/// <param name="PublicUrl">HUSKETY_PUBLIC_URL, nur fuer Links und Ausgaben.</param>
/// <param name="DefaultTimeZone">HUSKETY_DEFAULT_TIMEZONE, IANA-Name, Standard UTC.</param>
/// <param name="TrustedProxies">HUSKETY_TRUSTED_PROXIES, nur von diesen Adressen gelten Forwarded Headers.</param>
/// <param name="OutboundAllow">HUSKETY_OUTBOUND_ALLOW, interne Ziele, die ausgehende Aufrufe trotzdem erreichen duerfen.</param>
/// <param name="NtfyDefaultUrl">HUSKETY_NTFY_DEFAULT_URL, ntfy-Server fuer Konten ohne eigene Adresse.</param>
public sealed record HusketySettings(
    string ConnectionString,
    Uri? PublicUrl,
    string DefaultTimeZone,
    IReadOnlyList<IPNetwork> TrustedProxies,
    IReadOnlyList<IPNetwork> OutboundAllow,
    Uri? NtfyDefaultUrl = null);
