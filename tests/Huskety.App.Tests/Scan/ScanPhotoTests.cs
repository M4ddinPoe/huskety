using Huskety.App.Application.Abstractions;

namespace Huskety.App.Tests.Scan;

public sealed class ScanPhotoTests
{
    private readonly CancellationToken _ct = TestContext.Current.CancellationToken;

    [Fact]
    public async Task ReadAsync_KleinesFoto_LiestAllesOhneFreizugeben()
    {
        var released = 0;
        using var stream = new MemoryStream([1, 2, 3]);

        using var photo = await ScanPhoto.ReadAsync(stream, () => released++, _ct);

        Assert.Equal([1, 2, 3], photo.Bytes);
        Assert.Equal(0, released);
    }

    [Fact]
    public async Task ReadAsync_GroesserAlsGrenze_WirftUndGibtKopieFrei()
    {
        var released = 0;
        using var stream = new MemoryStream(new byte[ScanPhoto.MaxBytes + 1]);

        var exception = await Assert.ThrowsAsync<ScanImageException>(() => ScanPhoto.ReadAsync(stream, () => released++, _ct));

        Assert.Equal(ScanImageError.TooLarge, exception.Error);
        Assert.Equal(1, released);
    }

    [Fact]
    public void Dispose_LeertSpeicherUndGibtKopieGenauEinmalFrei()
    {
        var released = 0;
        var photo = new ScanPhoto([7, 8, 9], () => released++);

        photo.Dispose();
        photo.Dispose();

        Assert.Equal([0, 0, 0], photo.Bytes);
        Assert.Equal(1, released);
    }
}
