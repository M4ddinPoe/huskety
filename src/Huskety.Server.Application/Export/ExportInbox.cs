using System.Security.Cryptography;
using System.Text;

namespace Huskety.Server.Application.Export;

/// <summary>Kennung des Eingangs im Export. Der Server kennt den Eingang nur als Aufgaben ohne Liste.</summary>
internal static class ExportInbox
{
    private const int _versionByte = 6;
    private const int _variantByte = 8;

    /// <summary>
    /// Eine UUIDv7 je Konto: Zeitanteil aus dem Anlegen des Kontos, der Rest aus der Kontokennung. Sie bleibt von Export zu
    /// Export gleich und unterscheidet sich zwischen Konten, damit Exporte mehrerer Konten nicht kollidieren.
    /// </summary>
    public static Guid IdFor(Guid userId, DateTimeOffset accountCreatedAt)
    {
        var bytes = SHA256.HashData(Encoding.UTF8.GetBytes("huskety-export-inbox:" + userId.ToString("D")))[..16];
        var milliseconds = Math.Max(0, accountCreatedAt.ToUnixTimeMilliseconds());
        for (var index = 0; index < 6; index++)
        {
            bytes[index] = (byte)(milliseconds >> (8 * (5 - index)));
        }

        bytes[_versionByte] = (byte)(0x70 | (bytes[_versionByte] & 0x0F));
        bytes[_variantByte] = (byte)(0x80 | (bytes[_variantByte] & 0x3F));
        return new Guid(bytes, bigEndian: true);
    }
}
