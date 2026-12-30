namespace Huskety.App.Tests.Scan;

/// <summary>Liest die Marker eines JPEGs bis zum Start der Bilddaten (SOS), dort stehen alle Metadaten.</summary>
internal static class JpegSegments
{
    public const byte App1 = 0xE1;
    public const byte Dqt = 0xDB;

    private const byte _startOfScan = 0xDA;

    /// <summary>Marker und Nutzdaten jedes Segments vor SOS, in Reihenfolge.</summary>
    public static IReadOnlyList<(byte Marker, byte[] Payload)> Read(byte[] jpeg)
    {
        Assert.True(jpeg is [0xFF, 0xD8, ..], "Kein JPEG.");
        var segments = new List<(byte, byte[])>();
        var position = 2;
        while (position + 4 <= jpeg.Length && jpeg[position] == 0xFF)
        {
            var marker = jpeg[position + 1];
            var length = (jpeg[position + 2] << 8) | jpeg[position + 3];
            segments.Add((marker, jpeg[(position + 4)..(position + 2 + length)]));
            if (marker == _startOfScan)
            {
                break;
            }

            position += 2 + length;
        }

        return segments;
    }

    /// <summary>Die ersten Werte der ersten Quantisierungstabelle (8 Bit, Zickzack-Reihenfolge).</summary>
    public static byte[] FirstQuantization(byte[] jpeg, int count)
    {
        var payload = Read(jpeg).First(segment => segment.Marker == Dqt).Payload;
        return payload[1..(1 + count)];
    }
}
