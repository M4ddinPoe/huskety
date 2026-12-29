using Huskety.Domain.Accounts;
using Huskety.Server.Application.Configuration;
using Huskety.Server.Application.Startup;

namespace Huskety.Server.Api.Composition;

/// <summary>
/// Liest HUSKETY_DB, HUSKETY_PUBLIC_URL, HUSKETY_DEFAULT_TIMEZONE, HUSKETY_TRUSTED_PROXIES, HUSKETY_OUTBOUND_ALLOW
/// und HUSKETY_NTFY_DEFAULT_URL.
/// </summary>
internal static class HusketySettingsReader
{
    public const string DatabaseKey = "HUSKETY_DB";
    public const string PublicUrlKey = "HUSKETY_PUBLIC_URL";
    public const string DefaultTimeZoneKey = "HUSKETY_DEFAULT_TIMEZONE";
    public const string TrustedProxiesKey = "HUSKETY_TRUSTED_PROXIES";
    public const string OutboundAllowKey = "HUSKETY_OUTBOUND_ALLOW";
    public const string NtfyDefaultUrlKey = "HUSKETY_NTFY_DEFAULT_URL";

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
            NetworkListParser.Parse(configuration[OutboundAllowKey], OutboundAllowKey),
            ReadNtfyDefaultUrl(configuration[NtfyDefaultUrlKey]));
    }

    private static Uri? ReadPublicUrl(string? value) => ReadUrl(value, PublicUrlKey);

    private static Uri? ReadNtfyDefaultUrl(string? value)
    {
        var url = ReadUrl(value, NtfyDefaultUrlKey);
        if (url is not null && !NtfySettings.IsValidServerUrl(url.OriginalString))
        {
            throw new StartupException($"{NtfyDefaultUrlKey} darf keine Anmeldedaten, Abfrage oder Fragment enthalten.");
        }

        return url;
    }

    private static Uri? ReadUrl(string? value, string key)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return null;
        }

        if (!Uri.TryCreate(value.Trim(), UriKind.Absolute, out var url) || url.Scheme is not ("http" or "https"))
        {
            throw new StartupException($"{key} ist keine gueltige http(s)-Adresse.");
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
