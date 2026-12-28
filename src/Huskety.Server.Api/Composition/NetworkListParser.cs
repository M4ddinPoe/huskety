using System.Net;
using Huskety.Server.Application.Startup;

namespace Huskety.Server.Api.Composition;

/// <summary>
/// Wandelt eine kommagetrennte Liste aus IPs und CIDR-Netzen um (HUSKETY_TRUSTED_PROXIES, HUSKETY_OUTBOUND_ALLOW).
/// </summary>
internal static class NetworkListParser
{
    public static IReadOnlyList<IPNetwork> Parse(string? value, string key)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return [];
        }

        return value
            .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Select(entry => ParseEntry(entry, key))
            .ToList();
    }

    private static IPNetwork ParseEntry(string entry, string key)
    {
        if (IPNetwork.TryParse(entry, out var network))
        {
            return network;
        }

        if (IPAddress.TryParse(entry, out var address))
        {
            return new IPNetwork(address, address.GetAddressBytes().Length * 8);
        }

        throw new StartupException($"{key} enthaelt einen ungueltigen Eintrag: {entry}");
    }
}
