using Huskety.App.Infrastructure.Scan;
using SkiaSharp;

namespace Huskety.App.Tests.Scan;

/// <summary>
/// Das Testbild ist 400 x 200 Pixel gross, oben links rot (R), oben rechts blau (B), unten links gruen (G),
/// unten rechts gelb (Y). Erwartet sind die Farben der vier Ecken des aufrechten Ergebnisses.
/// </summary>
public sealed class ScanImageOrientationTests
{
    private const int _width = 400;
    private const int _height = 200;

    private readonly ScanImagePreparer _preparer = new();

    [Theory]
    [InlineData(1, "RBGY", false)]
    [InlineData(2, "BRYG", false)]
    [InlineData(3, "YGBR", false)]
    [InlineData(4, "GYRB", false)]
    [InlineData(5, "RGBY", true)]
    [InlineData(6, "GRYB", true)]
    [InlineData(7, "YBGR", true)]
    [InlineData(8, "BYRG", true)]
    public void Prepare_ExifAusrichtung_DrehtBildAufrecht(ushort orientation, string corners, bool swapsSides)
    {
        var photo = ExifSegment.Insert(TestPhotos.Jpeg(_width, _height), orientation);

        var result = _preparer.Prepare(photo);

        using var bitmap = SKBitmap.Decode(result);
        Assert.Equal(swapsSides ? (_height, _width) : (_width, _height), (bitmap.Width, bitmap.Height));
        Assert.Equal(corners, Corners(bitmap));
    }

    [Fact]
    public void Prepare_OhneExif_BehaeltAusrichtung()
    {
        var photo = TestPhotos.Jpeg(_width, _height);

        var result = _preparer.Prepare(photo);

        using var bitmap = SKBitmap.Decode(result);
        Assert.Equal("RBGY", Corners(bitmap));
    }

    /// <summary>Farbe in der Mitte jedes Viertels, gelesen als Buchstabe.</summary>
    private static string Corners(SKBitmap bitmap)
    {
        var (left, right) = (bitmap.Width / 4, bitmap.Width * 3 / 4);
        var (top, bottom) = (bitmap.Height / 4, bitmap.Height * 3 / 4);
        return string.Concat(
            Name(bitmap.GetPixel(left, top)),
            Name(bitmap.GetPixel(right, top)),
            Name(bitmap.GetPixel(left, bottom)),
            Name(bitmap.GetPixel(right, bottom)));
    }

    private static char Name(SKColor color) => (color.Red > 128, color.Green > 128, color.Blue > 128) switch
    {
        (true, false, false) => 'R',
        (false, false, true) => 'B',
        (false, true, false) => 'G',
        (true, true, false) => 'Y',
        _ => '?',
    };
}
