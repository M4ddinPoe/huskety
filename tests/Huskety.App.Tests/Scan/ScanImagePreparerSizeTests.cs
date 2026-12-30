using Huskety.App.Infrastructure.Scan;
using SkiaSharp;

namespace Huskety.App.Tests.Scan;

public sealed class ScanImagePreparerSizeTests
{
    private readonly ScanImagePreparer _preparer = new();

    private static (int Width, int Height) SizeOf(byte[] jpeg)
    {
        using var codec = SKCodec.Create(SKData.CreateCopy(jpeg));
        Assert.NotNull(codec);
        Assert.Equal(SKEncodedImageFormat.Jpeg, codec.EncodedFormat);
        return (codec.Info.Width, codec.Info.Height);
    }

    [Theory]
    [InlineData(4000, 3000, 2048, 1536)]
    [InlineData(3000, 4000, 1536, 2048)]
    [InlineData(4096, 4096, 2048, 2048)]
    [InlineData(2050, 1001, 2048, 1000)]
    public void Prepare_LangeSeiteUeber2048_VerkleinertAuf2048(int width, int height, int expectedWidth, int expectedHeight)
    {
        var photo = TestPhotos.Jpeg(width, height);

        var result = _preparer.Prepare(photo);

        Assert.Equal((expectedWidth, expectedHeight), SizeOf(result));
    }

    [Theory]
    [InlineData(1000, 800)]
    [InlineData(2048, 1024)]
    [InlineData(31, 17)]
    public void Prepare_LangeSeiteHoechstens2048_VergroessertNicht(int width, int height)
    {
        var photo = TestPhotos.Jpeg(width, height);

        var result = _preparer.Prepare(photo);

        Assert.Equal((width, height), SizeOf(result));
    }

    [Fact]
    public void Prepare_GrossesHochformatMitDrehung_VerkleinertDasAufrechteBild()
    {
        var photo = ExifSegment.Insert(TestPhotos.Jpeg(3000, 4000), orientation: 6);

        var result = _preparer.Prepare(photo);

        Assert.Equal((2048, 1536), SizeOf(result));
    }

    [Fact]
    public void Prepare_Png_LiefertJpeg()
    {
        var photo = TestPhotos.Png(300, 200);

        var result = _preparer.Prepare(photo);

        Assert.Equal((300, 200), SizeOf(result));
    }

    [Fact]
    public void Prepare_Ergebnis_IstMitQualitaet85Kodiert()
    {
        var photo = TestPhotos.Jpeg(300, 200);

        var result = _preparer.Prepare(photo);

        // Standard-Luminanztabelle (16, 11, 12, ...) bei Qualitaet 85 skaliert mit 30 %: (16 * 30 + 50) / 100 = 5 usw.
        Assert.Equal([5, 3, 4], JpegSegments.FirstQuantization(result, 3));
    }
}
