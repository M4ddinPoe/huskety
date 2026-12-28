using System.Net;
using Huskety.Server.Application.Configuration;
using Huskety.Server.Application.Startup;

namespace Huskety.Server.Api.Composition;

/// <summary>
/// Liest HUSKETY_DB, HUSKETY_PUBLIC_URL, HUSKETY_DEFAULT_TIMEZONE, HUSKETY_TRUSTED_PROXIES und HUSKETY_OUTBOUND_ALLOW.
/// </summary>
internal static class HusketySettingsReader
{
    public const string DatabaseKey = "HUSKETY_DB";
    public const string PublicUrlKey = "HUSKETY_PUBLIC_URL";
    public const string DefaultTimeZoneKey = "HUSKETY_DEFAULT_TIMEZONE";
    public const string TrustedProxiesKey = "HUSKETY_TRUSTED_PROXIES";
    public const string OutboundAllowKey = "HUSKETY_OUTBOUND_ALLOW";

    public static HusketySettings Read(IConfiguration configuration)
    {
        var connectionString = configuration[DatabaseKey];
        if (string.IsNullOrWhiteSpace(connectionString))
        {
            throw new StartupException(
                $"{DatabaseKey} fehlt. Bitte den Npgsql-Connection-String der PostgreSQL-Datenbank angeben.");
        }

        return new HusketySettings(
            connectionString,
            ReadPublicUrl(configuration[PublicUrlKey]),
            ReadTimeZone(configuration[DefaultTimeZoneKey]),
            NetworkListParser.Parse(configuration[TrustedProxiesKey], TrustedProxiesKey),
            NetworkListParser.Parse(configuration[OutboundAllowKey], OutboundAllowKey));
    }

    private static Uri? ReadPublicUrl(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return null;
        }

        if (!Uri.TryCreate(value, UriKind.Absolute, out var url) || url.Scheme is not ("http" or "https"))
        {
            throw new StartupException($"{PublicUrlKey} ist keine gueltige http(s)-Adresse.");
        }

        return url;
    }

    private static string ReadTimeZone(string? value)
    {
        var name = string.IsNullOrWhiteSpace(value) ? "UTC" : value.Trim();
        try
        {
            TimeZoneInfo.FindSystemTimeZoneById(name);
            return name;
        }
        catch (Exception exception) when (exception is TimeZoneNotFoundException or InvalidTimeZoneException)
        {
            throw new StartupException(
                $"{DefaultTimeZoneKey} ist kein bekannter IANA-Zeitzonenname (z. B. Europe/Berlin): {name}",
                exception);
        }
    }
}
