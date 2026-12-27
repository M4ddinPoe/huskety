using System.Net;
using Huskety.Server.Application.Startup;

namespace Huskety.Server.Api.Composition;

/// <summary>Wandelt eine kommaseparierte Liste aus IPs und CIDR-Netzen (HUSKETY_TRUSTED_PROXIES) um.</summary>
internal static class TrustedProxyParser
{
    public static IReadOnlyList<IPNetwork> Parse(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return [];
        }

        return value
            .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Select(ParseEntry)
            .ToList();
    }

    private static IPNetwork ParseEntry(string entry)
    {
        if (IPNetwork.TryParse(entry, out var network))
        {
            return network;
        }

        if (IPAddress.TryParse(entry, out var address))
        {
            return new IPNetwork(address, address.GetAddressBytes().Length * 8);
        }

        throw new StartupException(
            $"{HusketySettingsReader.TrustedProxiesKey} enthaelt einen ungueltigen Eintrag: {entry}");
    }
}
