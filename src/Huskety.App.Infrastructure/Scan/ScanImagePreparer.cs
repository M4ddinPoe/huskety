using Huskety.App.Application.Abstractions;
using SkiaSharp;

namespace Huskety.App.Infrastructure.Scan;

/// <summary>
/// Dreht ein Foto nach seiner EXIF-Ausrichtung, verkleinert es auf hoechstens <see cref="MaxLongSide"/> Pixel an der
/// langen Seite (kleinere Bilder bleiben, wie sie sind) und kodiert es neu als JPEG mit Qualitaet <see cref="JpegQuality"/>.
/// Weil nur die Pixel neu kodiert werden, enthaelt das Ergebnis keine Metadaten (kein Ort, kein Geraet).
/// </summary>
internal sealed class ScanImagePreparer : IScanImagePreparer
{
    public const int MaxLongSide = 2048;
    public const int JpegQuality = 85;
    public const long MaxBytes = 5L * 1024 * 1024;

    private static readonly SKSamplingOptions _sampling = new(SKFilterMode.Linear, SKMipmapMode.Linear);

    private readonly long _maxBytes;

    public ScanImagePreparer()
        : this(MaxBytes)
    {
    }

    /// <summary>Nur fuer Tests: eigene Groessengrenze, damit der Fehlerpfad ohne riesige Bilder pruefbar ist.</summary>
    internal ScanImagePreparer(long maxBytes) => _maxBytes = maxBytes;

    public byte[] Prepare(ReadOnlySpan<byte> photo)
    {
        var decoded = Decode(photo);
        using var bitmap = decoded.Bitmap;
        var jpeg = Render(bitmap, decoded.Origin, decoded.Target);
        if (jpeg.LongLength >= _maxBytes)
        {
            throw new ScanImageException(ScanImageError.TooLarge);
        }

        return jpeg;
    }

    /// <summary>Groesse des aufrechten Ergebnisses: die lange Seite hoechstens <see cref="MaxLongSide"/>, nie vergroessert.</summary>
    internal static SKSizeI TargetSize(SKSizeI upright)
    {
        var longSide = Math.Max(upright.Width, upright.Height);
        if (longSide <= MaxLongSide)
        {
            return upright;
        }

        var scale = (double)MaxLongSide / longSide;
        return new SKSizeI(Shrink(upright.Width, scale), Shrink(upright.Height, scale));
    }

    private static int Shrink(int side, double scale) => Math.Clamp((int)Math.Round(side * scale), 1, MaxLongSide);

    private static DecodedPhoto Decode(ReadOnlySpan<byte> photo)
    {
        if (photo.IsEmpty)
        {
            throw Unreadable();
        }

        using var data = SKData.CreateCopy(photo);
        using var codec = SKCodec.Create(data) ?? throw Unreadable();
        var stored = codec.Info.Size;
        if (stored.Width <= 0 || stored.Height <= 0)
        {
            throw Unreadable();
        }

        var origin = codec.EncodedOrigin;
        var upright = ScanOrientation.SwapsSides(origin) ? new SKSizeI(stored.Height, stored.Width) : stored;
        return new DecodedPhoto(DecodePixels(codec, DecodeSize(codec, stored)), origin, TargetSize(upright));
    }

    /// <summary>
    /// JPEGs lassen sich schon beim Lesen in Achteln verkleinern. Das spart bei grossen Handyfotos viel Speicher;
    /// das Format liefert dabei nie weniger als die gewuenschte Groesse, die genaue Verkleinerung folgt beim Zeichnen.
    /// </summary>
    private static SKSizeI DecodeSize(SKCodec codec, SKSizeI stored)
    {
        var longSide = Math.Max(stored.Width, stored.Height);
        return longSide <= MaxLongSide ? stored : codec.GetScaledDimensions((float)MaxLongSide / longSide);
    }

    private static SKBitmap DecodePixels(SKCodec codec, SKSizeI size)
    {
        var info = new SKImageInfo(size.Width, size.Height, SKImageInfo.PlatformColorType, SKAlphaType.Premul);
        var bitmap = new SKBitmap();
        if (!bitmap.TryAllocPixels(info) || codec.GetPixels(info, bitmap.GetPixels()) != SKCodecResult.Success)
        {
            bitmap.Dispose();
            throw Unreadable();
        }

        return bitmap;
    }

    private static byte[] Render(SKBitmap bitmap, SKEncodedOrigin origin, SKSizeI target)
    {
        var info = new SKImageInfo(target.Width, target.Height, SKImageInfo.PlatformColorType, SKAlphaType.Premul);
        using var surface = SKSurface.Create(info) ?? throw Unreadable();
        var canvas = surface.Canvas;
        canvas.Clear(SKColors.White);
        var (width, height) = ScanOrientation.SwapsSides(origin) ? (target.Height, target.Width) : (target.Width, target.Height);
        canvas.SetMatrix(ScanOrientation.Matrix(origin, width, height));
        using (var image = SKImage.FromBitmap(bitmap))
        {
            canvas.DrawImage(image, new SKRect(0, 0, width, height), _sampling);
        }

        using var snapshot = surface.Snapshot();
        using var jpeg = snapshot.Encode(SKEncodedImageFormat.Jpeg, JpegQuality) ?? throw Unreadable();
        return jpeg.ToArray();
    }

    private static ScanImageException Unreadable() => new(ScanImageError.Unreadable);
}
