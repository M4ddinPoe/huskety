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
