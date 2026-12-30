using Huskety.App.Application.Abstractions;
using Huskety.App.Infrastructure.Scan;

namespace Huskety.App.Tests.Scan;

public sealed class ScanImageErrorTests
{
    public static TheoryData<byte[]> Unreadable() => new()
    {
        Array.Empty<byte>(),
        "kein Bild"u8.ToArray(),
        new byte[] { 0xFF, 0xD8, 0xFF },
        Truncated(TestPhotos.Jpeg(400, 200)),
    };

    /// <summary>Kopf vollstaendig, Bilddaten abgeschnitten.</summary>
    private static byte[] Truncated(byte[] jpeg) => jpeg[..(jpeg.Length / 2)];

    [Theory]
    [MemberData(nameof(Unreadable))]
    public void Prepare_NichtLesbar_WirftUnreadable(byte[] photo)
    {
        var preparer = new ScanImagePreparer();

        var error = Assert.Throws<ScanImageException>(() => preparer.Prepare(photo));

        Assert.Equal(ScanImageError.Unreadable, error.Error);
    }

    [Fact]
    public void Prepare_ErgebnisGenauAnDerGrenze_WirftTooLarge()
    {
        var photo = TestPhotos.Jpeg(400, 200);
        var size = new ScanImagePreparer().Prepare(photo).Length;
        var preparer = new ScanImagePreparer(maxBytes: size);

        var error = Assert.Throws<ScanImageException>(() => preparer.Prepare(photo));

        Assert.Equal(ScanImageError.TooLarge, error.Error);
    }

    [Fact]
    public void Prepare_ErgebnisKnappUnterDerGrenze_LiefertBild()
    {
        var photo = TestPhotos.Jpeg(400, 200);
        var size = new ScanImagePreparer().Prepare(photo).Length;
        var preparer = new ScanImagePreparer(maxBytes: size + 1);

        var result = preparer.Prepare(photo);

        Assert.Equal(size, result.Length);
    }

    [Fact]
    public void MaxBytes_Standard_IstFuenfMegabyte()
    {
        Assert.Equal(5L * 1024 * 1024, ScanImagePreparer.MaxBytes);
    }
}
