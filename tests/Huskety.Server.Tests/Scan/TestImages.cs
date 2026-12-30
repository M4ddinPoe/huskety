using Huskety.Server.Application.Scan;

namespace Huskety.Server.Tests.Scan;

/// <summary>Im Test erzeugte Bilddaten: nur die Kennung des Formats und Fuellbytes, kein echtes Foto.</summary>
internal static class TestImages
{
    public static byte[] Png(int length = 64) => WithSignature([0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A], length);

    public static byte[] Jpeg(int length = 64) => WithSignature([0xFF, 0xD8, 0xFF, 0xE0], length);

    /// <summary>Ein PNG, das genau ein Byte groesser als erlaubt ist.</summary>
    public static byte[] TooLarge() => Png(ScanImage.MaxBytes + 1);

    /// <summary>Ein GIF, also weder JPEG noch PNG.</summary>
    public static byte[] Gif() => WithSignature("GIF89a"u8.ToArray(), 64);

    private static byte[] WithSignature(byte[] signature, int length)
    {
        var image = new byte[length];
        signature.CopyTo(image, 0);
        for (var i = signature.Length; i < length; i++)
        {
            image[i] = (byte)(i % 251);
        }

        return image;
    }
}
