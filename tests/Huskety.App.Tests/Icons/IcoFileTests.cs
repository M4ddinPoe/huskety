using System.Buffers.Binary;

namespace Huskety.App.Tests.Icons;

/// <summary>Prueft den Aufbau der versionierten huskety.ico, die generate.swift von Hand serialisiert.</summary>
public sealed class IcoFileTests
{
    private static readonly int[] _expectedSizes = [16, 20, 24, 32, 40, 48, 64, 128, 256];
    private static readonly byte[] _pngSignature = [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A];

    private const int _headerLength = 6;
    private const int _entryLength = 16;

    private readonly byte[] _file = File.ReadAllBytes(FindIcon());

    [Fact]
    public void Header_Icon_HatTypIcoUndNeunEintraege()
    {
        Assert.Equal(0, U16(0));
        Assert.Equal(1, U16(2));
        Assert.Equal(_expectedSizes.Length, U16(4));
    }

    [Fact]
    public void Eintraege_Verzeichnis_HabenErwarteteGroessenUndFormat()
    {
        for (var i = 0; i < _expectedSizes.Length; i++)
        {
            var entry = _headerLength + (i * _entryLength);
            Assert.Equal(_expectedSizes[i] % 256, _file[entry]);
            Assert.Equal(_expectedSizes[i] % 256, _file[entry + 1]);
            Assert.Equal(1, U16(entry + 4));
            Assert.Equal(32, U16(entry + 6));
        }
    }

    [Fact]
    public void Eintraege_Offsets_LiegenLueckenlosHintereinanderUndEndenAmDateiende()
    {
        var expected = _headerLength + (_entryLength * _expectedSizes.Length);
        for (var i = 0; i < _expectedSizes.Length; i++)
        {
            var entry = _headerLength + (i * _entryLength);
            Assert.Equal(expected, (int)U32(entry + 12));
            expected += (int)U32(entry + 8);
        }

        Assert.Equal(_file.Length, expected);
    }

    [Fact]
    public void Bilder_GroesseDreiHundertSechsundfuenfzig_IstPng()
    {
        var (offset, _) = Entry(_expectedSizes.Length - 1);

        Assert.Equal(_pngSignature, _file.AsSpan(offset, _pngSignature.Length).ToArray());
        Assert.Equal(256, BinaryPrimitives.ReadInt32BigEndian(_file.AsSpan(offset + 16)));
        Assert.Equal(256, BinaryPrimitives.ReadInt32BigEndian(_file.AsSpan(offset + 20)));
    }

    [Fact]
    public void Bilder_KleineGroessen_SindBmpMitMaskeUndPassendemKopf()
    {
        for (var i = 0; i < _expectedSizes.Length - 1; i++)
        {
            var size = _expectedSizes[i];
            var (offset, length) = Entry(i);

            Assert.Equal(40, (int)U32(offset));
            Assert.Equal(size, (int)U32(offset + 4));
            Assert.Equal(size * 2, (int)U32(offset + 8));
            Assert.Equal(1, U16(offset + 12));
            Assert.Equal(32, U16(offset + 14));
            var mask = (size + 31) / 32 * 4 * size;
            Assert.Equal(40 + (size * size * 4) + mask, length);
        }
    }

    [Fact]
    public void Bilder_KleineGroessen_HabenDurchsichtigeEckenUndDeckendeMitte()
    {
        for (var i = 0; i < _expectedSizes.Length - 1; i++)
        {
            var size = _expectedSizes[i];
            var (offset, _) = Entry(i);
            var pixels = offset + 40;

            Assert.Equal(0, _file[pixels + 3]);
            Assert.Equal(255, _file[pixels + (((size / 2 * size) + (size / 2)) * 4) + 3]);
        }
    }

    [Fact]
    public void Bilder_KleineGroessen_HabenKachelFarbeInRichtigerKanalReihenfolge()
    {
        for (var i = 0; i < _expectedSizes.Length - 1; i++)
        {
            var size = _expectedSizes[i];
            var (offset, _) = Entry(i);

            AssertTile(Pixel(offset, size, 1, size / 2), 255, 0);
        }
    }

    [Fact]
    public void Bilder_KleineGroessen_SindNichtKopfstehend()
    {
        for (var i = 0; i < _expectedSizes.Length - 1; i++)
        {
            var size = _expectedSizes[i];
            var (offset, _) = Entry(i);

            var muzzle = Pixel(offset, size, size / 2, size * 82 / 100);
            var forehead = Pixel(offset, size, size / 2, size * 18 / 100);

            Assert.Equal(255, muzzle.A);
            Assert.All([muzzle.R, muzzle.G, muzzle.B], channel => Assert.InRange(channel, 0xE0, 0xFF));
            AssertTile(forehead, 255, 0);
        }
    }

    [Fact]
    public void Bilder_KleineGroessen_HabenRandPixelOhneVormultiplikation()
    {
        for (var i = 2; i < _expectedSizes.Length - 1; i++)
        {
            var size = _expectedSizes[i];
            var (offset, _) = Entry(i);
            var edge = CornerPixels(offset, size).Where(p => p.A is >= 128 and < 255).ToList();

            Assert.NotEmpty(edge);
            Assert.All(edge, p => AssertTile(p, p.A, 6));
        }
    }

    private static void AssertTile((byte B, byte G, byte R, byte A) pixel, int alpha, int tolerance)
    {
        Assert.Equal(alpha, pixel.A);
        Assert.InRange(pixel.R, 0x7D - tolerance, 0x7D + tolerance);
        Assert.InRange(pixel.G, 0xD3 - tolerance, 0xD3 + tolerance);
        Assert.InRange(pixel.B, 0xF7 - tolerance, Math.Min(255, 0xF7 + tolerance));
    }

    private IEnumerable<(byte B, byte G, byte R, byte A)> CornerPixels(int offset, int size)
    {
        for (var y = 0; y < size / 4; y++)
        {
            for (var x = 0; x < size / 4; x++)
            {
                yield return Pixel(offset, size, x, y);
            }
        }
    }

    /// <summary>Liest ein Pixel (x, y von oben links); BMP speichert Zeilen von unten nach oben als B, G, R, A.</summary>
    private (byte B, byte G, byte R, byte A) Pixel(int offset, int size, int x, int y)
    {
        var position = offset + 40 + (((size - 1 - y) * size) + x) * 4;
        return (_file[position], _file[position + 1], _file[position + 2], _file[position + 3]);
    }

    private static string FindIcon()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory is not null)
        {
            var candidate = Path.Combine(directory.FullName, "src", "Huskety.App", "Assets", "Icons", "huskety.ico");
            if (File.Exists(candidate))
            {
                return candidate;
            }

            directory = directory.Parent;
        }

        throw new FileNotFoundException("huskety.ico wurde nicht gefunden.");
    }

    private (int Offset, int Length) Entry(int index)
    {
        var entry = _headerLength + (index * _entryLength);
        return ((int)U32(entry + 12), (int)U32(entry + 8));
    }

    private int U16(int position) => BinaryPrimitives.ReadUInt16LittleEndian(_file.AsSpan(position));

    private uint U32(int position) => BinaryPrimitives.ReadUInt32LittleEndian(_file.AsSpan(position));
}
