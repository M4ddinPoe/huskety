using System.Net;
using System.Net.Sockets;

namespace Huskety.App.Application.Account;

/// <summary>Adressen, bei denen HTTP nach ausdruecklicher Bestaetigung erlaubt ist (Tests im Heimnetz).</summary>
internal static class PrivateNetworks
{
    public static bool IsPrivate(IPAddress address)
    {
        if (address.IsIPv4MappedToIPv6)
        {
            address = address.MapToIPv4();
        }

        var bytes = address.GetAddressBytes();
        return address.AddressFamily switch
        {
            AddressFamily.InterNetwork => IsPrivateV4(bytes),
            AddressFamily.InterNetworkV6 => IPAddress.IsLoopback(address)
                || (bytes[0] & 0xFE) == 0xFC
                || (bytes[0] == 0xFE && (bytes[1] & 0xC0) == 0x80),
            _ => false,
        };
    }

    private static bool IsPrivateV4(byte[] b) =>
        b[0] == 127
        || b[0] == 10
        || (b[0] == 172 && b[1] is >= 16 and <= 31)
        || (b[0] == 192 && b[1] == 168)
        || (b[0] == 169 && b[1] == 254)
        || (b[0] == 100 && b[1] is >= 64 and <= 127);
}
