using System.Net;
using System.Net.Sockets;

namespace Huskety.Server.Infrastructure.Outbound;

/// <summary>Adressen, die ausgehende Aufrufe ohne Freigabe nie erreichen duerfen.</summary>
internal static class BlockedNetworks
{
    private static readonly IPNetwork _nat64 = IPNetwork.Parse("64:ff9b::/96");

    private static readonly IPNetwork[] _networks =
    [
        // IPv4: "dieses" Netz, privat, Carrier-Grade-NAT, Loopback, Link-Local (samt 169.254.169.254),
        // IETF-Protokolle, Benchmark, Multicast, reserviert und Broadcast.
        IPNetwork.Parse("0.0.0.0/8"),
        IPNetwork.Parse("10.0.0.0/8"),
        IPNetwork.Parse("100.64.0.0/10"),
        IPNetwork.Parse("127.0.0.0/8"),
        IPNetwork.Parse("169.254.0.0/16"),
        IPNetwork.Parse("172.16.0.0/12"),
        IPNetwork.Parse("192.0.0.0/24"),
        IPNetwork.Parse("192.168.0.0/16"),
        IPNetwork.Parse("198.18.0.0/15"),
        IPNetwork.Parse("224.0.0.0/4"),
        IPNetwork.Parse("240.0.0.0/4"),

        // IPv6: unspezifiziert, Loopback und IPv4-kompatibel (::/96), lokales NAT64, Unique Local (fc00::/7,
        // z. B. fd00::1), Link-Local, Site-Local und Multicast.
        IPNetwork.Parse("::/96"),
        IPNetwork.Parse("64:ff9b:1::/48"),
        IPNetwork.Parse("fc00::/7"),
        IPNetwork.Parse("fe80::/10"),
        IPNetwork.Parse("fec0::/10"),
        IPNetwork.Parse("ff00::/8"),
    ];

    /// <summary>
    /// Wandelt IPv4-Adressen in IPv6-Huellen (::ffff:a.b.c.d, NAT64 64:ff9b::a.b.c.d) in ihre IPv4-Adresse um,
    /// damit z. B. ::ffff:127.0.0.1 wie 127.0.0.1 behandelt wird.
    /// </summary>
    public static IPAddress Unwrap(IPAddress address)
    {
        if (address.IsIPv4MappedToIPv6)
        {
            return address.MapToIPv4();
        }

        if (address.AddressFamily == AddressFamily.InterNetworkV6 && _nat64.Contains(address))
        {
            return new IPAddress(address.GetAddressBytes().AsSpan(12, 4));
        }

        return address;
    }

    /// <summary>Gesperrt, wenn die Adresse (nach <see cref="Unwrap"/>) in einem der Netze liegt.</summary>
    public static bool Contains(IPAddress address)
    {
        var unwrapped = Unwrap(address);
        return _networks.Any(network => network.Contains(unwrapped));
    }
}
