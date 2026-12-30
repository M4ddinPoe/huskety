using System.Text;
using Huskety.App.Infrastructure.Scan;
using SkiaSharp;

namespace Huskety.App.Tests.Scan;

public sealed class ScanImageMetadataTests
{
    private readonly ScanImagePreparer _preparer = new();

    private static bool Contains(byte[] data, string text) => data.AsSpan().IndexOf(Encoding.ASCII.GetBytes(text)) >= 0;

    [Fact]
    public void Prepare_FotoMitExif_ErgebnisHatKeinApp1Segment()
    {
        var photo = ExifSegment.Insert(TestPhotos.Jpeg(400, 200), orientation: 6);
        Assert.Contains(JpegSegments.Read(photo), segment => segment.Marker == JpegSegments.App1);

        var result = _preparer.Prepare(photo);

        Assert.DoesNotContain(JpegSegments.Read(result), segment => segment.Marker == JpegSegments.App1);
    }

    [Fact]
    public void Prepare_FotoMitExif_ErgebnisEnthaeltWederExifNochGeraetNochOrt()
    {
        var photo = ExifSegment.Insert(TestPhotos.Jpeg(400, 200), orientation: 3);
        Assert.True(Contains(photo, "Exif") && Contains(photo, ExifSegment.Make));

        var result = _preparer.Prepare(photo);

        Assert.False(Contains(result, "Exif"));
        Assert.False(Contains(result, ExifSegment.Make));
        Assert.DoesNotContain(JpegSegments.Read(result), segment => segment.Marker is > 0xE0 and <= 0xEF or 0xFE);
    }

    [Fact]
    public void Prepare_FotoMitExif_ErgebnisHatKeineAusrichtungMehr()
    {
        var photo = ExifSegment.Insert(TestPhotos.Jpeg(400, 200), orientation: 8);
        using (var input = SKCodec.Create(SKData.CreateCopy(photo)))
        {
            Assert.Equal(SKEncodedOrigin.LeftBottom, input.EncodedOrigin);
        }

        var result = _preparer.Prepare(photo);

        using var output = SKCodec.Create(SKData.CreateCopy(result));
        Assert.Equal(SKEncodedOrigin.TopLeft, output.EncodedOrigin);
    }
}
