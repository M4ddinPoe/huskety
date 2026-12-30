namespace Huskety.Server.Application.Scan;

/// <summary>Regeln fuer das Bild eines Scans: hoechstens 5 MB, JPEG oder PNG, erkannt am Inhalt statt an der Angabe des Clients.</summary>
public static class ScanImage
{
    /// <summary>Hoechste Groesse des Bildes in Byte (5 MB).</summary>
    public const int MaxBytes = 5 * 1024 * 1024;

    public const string Jpeg = "image/jpeg";

    public const string Png = "image/png";

    private static ReadOnlySpan<byte> JpegSignature => [0xFF, 0xD8, 0xFF];

    private static ReadOnlySpan<byte> PngSignature => [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A];

    /// <summary><see cref="Jpeg"/> oder <see cref="Png"/> anhand der ersten Bytes, sonst <c>null</c>.</summary>
    public static string? MediaTypeOf(ReadOnlySpan<byte> image)
    {
        if (image.StartsWith(JpegSignature))
        {
            return Jpeg;
        }

        return image.StartsWith(PngSignature) ? Png : null;
    }
}
