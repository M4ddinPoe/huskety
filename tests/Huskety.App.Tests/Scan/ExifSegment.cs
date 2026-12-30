using System.Buffers.Binary;
using System.Text;

namespace Huskety.App.Tests.Scan;

/// <summary>
/// Baut ein EXIF-Segment (APP1) mit Ausrichtung, Kameramarke und GPS-Breite von Hand und setzt es direkt hinter
/// den Start eines JPEGs. TIFF-Kopf in Big Endian ("MM"), alle Versaetze ab dem TIFF-Kopf.
/// </summary>
internal static class ExifSegment
{
    public const string Make = "TestCam";

    private const int _ifd0Offset = 8;
    private const int _ifd0Size = 2 + (3 * 12) + 4;
    private const int _makeOffset = _ifd0Offset + _ifd0Size;
    private const int _gpsOffset = _makeOffset + 8;
    private const int _gpsSize = 2 + (2 * 12) + 4;
    private const int _latitudeOffset = _gpsOffset + _gpsSize;
    private const int _tiffSize = _latitudeOffset + 24;

    private const ushort _ascii = 2;
    private const ushort _short = 3;
    private const ushort _long = 4;
    private const ushort _rational = 5;

    /// <summary>Fuegt das Segment hinter SOI (FF D8) ein.</summary>
    public static byte[] Insert(byte[] jpeg, ushort orientation)
    {
        var segment = Build(orientation);
        return [.. jpeg.AsSpan(0, 2), .. segment, .. jpeg.AsSpan(2)];
    }

    private static byte[] Build(ushort orientation)
    {
        var tiff = new byte[_tiffSize];
        "MM"u8.CopyTo(tiff);
        BinaryPrimitives.WriteUInt16BigEndian(tiff.AsSpan(2), 42);
        BinaryPrimitives.WriteUInt32BigEndian(tiff.AsSpan(4), _ifd0Offset);

        BinaryPrimitives.WriteUInt16BigEndian(tiff.AsSpan(_ifd0Offset), 3);
        Entry(tiff, _ifd0Offset + 2, 0x010F, _ascii, 8, _makeOffset);
        Entry(tiff, _ifd0Offset + 14, 0x0112, _short, 1, (uint)orientation << 16);
        Entry(tiff, _ifd0Offset + 26, 0x8825, _long, 1, _gpsOffset);
        Encoding.ASCII.GetBytes(Make + "\0").CopyTo(tiff, _makeOffset);

        BinaryPrimitives.WriteUInt16BigEndian(tiff.AsSpan(_gpsOffset), 2);
        Entry(tiff, _gpsOffset + 2, 0x0001, _ascii, 2, (uint)'N' << 24);
        Entry(tiff, _gpsOffset + 14, 0x0002, _rational, 3, _latitudeOffset);
        WriteLatitude(tiff.AsSpan(_latitudeOffset));

        byte[] header = [0xFF, 0xE1, 0, 0, .. "Exif\0\0"u8];
        BinaryPrimitives.WriteUInt16BigEndian(header.AsSpan(2), (ushort)(header.Length - 2 + tiff.Length));
        return [.. header, .. tiff];
    }

    private static void Entry(byte[] tiff, int at, ushort tag, ushort type, uint count, uint value)
    {
        var span = tiff.AsSpan(at, 12);
        BinaryPrimitives.WriteUInt16BigEndian(span, tag);
        BinaryPrimitives.WriteUInt16BigEndian(span[2..], type);
        BinaryPrimitives.WriteUInt32BigEndian(span[4..], count);
        BinaryPrimitives.WriteUInt32BigEndian(span[8..], value);
    }

    /// <summary>52° 31' 12" als drei Brueche (Zaehler, Nenner).</summary>
    private static void WriteLatitude(Span<byte> target)
    {
        uint[] parts = [52, 1, 31, 1, 12, 1];
        for (var i = 0; i < parts.Length; i++)
        {
            BinaryPrimitives.WriteUInt32BigEndian(target[(i * 4)..], parts[i]);
        }
    }
}
