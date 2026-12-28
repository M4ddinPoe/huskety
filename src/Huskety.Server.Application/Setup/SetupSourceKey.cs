using System.Net;
using System.Net.Sockets;

namespace Huskety.Server.Application.Setup;

/// <summary>
/// Fasst Quelladressen fuer die Zaehlung der Fehlversuche zusammen: IPv4 einzeln, IPv6 je /64-Netz, damit ein
/// Angreifer nicht innerhalb seines Netzes die Adresse wechselt. Ohne Adresse gilt der feste Schluessel <c>unknown</c>.
/// </summary>
internal static class SetupSourceKey
{
    public const string Unknown = "unknown";

    private const int _prefixBytes = 8;

    public static string Of(IPAddress? address)
    {
        if (address is null)
        {
            return Unknown;
        }

        if (address.IsIPv4MappedToIPv6)
        {
            return address.MapToIPv4().ToString();
        }

        if (address.AddressFamily != AddressFamily.InterNetworkV6)
        {
            return address.ToString();
        }

        var bytes = address.GetAddressBytes();
        Array.Clear(bytes, _prefixBytes, bytes.Length - _prefixBytes);
        return new IPAddress(bytes) + "/64";
    }
}
