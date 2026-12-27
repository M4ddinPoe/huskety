using System.Security.Cryptography;
using System.Text;

namespace Huskety.App.Infrastructure.Sync;

/// <summary>
/// Der einzige Ort, der den Platzhalter <see cref="Guid.Empty"/> ("auf diesem Geraet geschrieben") als Geraete-ID liest.
/// Alle Vergleiche beim Zusammenfuehren gehen durch <see cref="Resolve"/>.
/// </summary>
internal static class SyncDevice
{
    /// <summary>Die echte Geraete-ID eines gespeicherten Wertes: der Platzhalter wird durch die eigene ID ersetzt.</summary>
    public static Guid Resolve(Guid stored, Guid own) => stored == Guid.Empty ? own : stored;

    /// <summary>
    /// Die Geraete-ID eines abgeholten Wertes. Der Server liefert UUIDs; alles andere wird deterministisch auf eine UUID
    /// abgebildet, damit nie der Platzhalter gespeichert wird.
    /// </summary>
    public static Guid Parse(string device)
    {
        if (Guid.TryParse(device, out var id) && id != Guid.Empty)
        {
            return id;
        }

        return new Guid(SHA256.HashData(Encoding.UTF8.GetBytes(device)).AsSpan(0, 16));
    }
}
