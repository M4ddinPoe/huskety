using SkiaSharp;

namespace Huskety.App.Tests.Scan;

/// <summary>Im Test erzeugte Bilder, keine echten Fotos.</summary>
internal static class TestPhotos
{
    public static readonly SKColor TopLeft = SKColors.Red;
    public static readonly SKColor TopRight = SKColors.Blue;
    public static readonly SKColor BottomLeft = new(0, 255, 0);
    public static readonly SKColor BottomRight = SKColors.Yellow;

    /// <summary>JPEG mit vier einfarbigen Vierteln, damit Drehung und Spiegelung am Ergebnis erkennbar sind.</summary>
    public static byte[] Jpeg(int width, int height) => Encode(Quadrants(width, height), SKEncodedImageFormat.Jpeg);

    public static byte[] Png(int width, int height) => Encode(Quadrants(width, height), SKEncodedImageFormat.Png);

    private static SKImage Quadrants(int width, int height)
    {
        using var surface = SKSurface.Create(new SKImageInfo(width, height));
        var canvas = surface.Canvas;
        var halfWidth = width / 2f;
        var halfHeight = height / 2f;
        Fill(canvas, new SKRect(0, 0, halfWidth, halfHeight), TopLeft);
        Fill(canvas, new SKRect(halfWidth, 0, width, halfHeight), TopRight);
        Fill(canvas, new SKRect(0, halfHeight, halfWidth, height), BottomLeft);
        Fill(canvas, new SKRect(halfWidth, halfHeight, width, height), BottomRight);
        return surface.Snapshot();
    }

    private static void Fill(SKCanvas canvas, SKRect rect, SKColor color)
    {
        using var paint = new SKPaint { Color = color };
        canvas.DrawRect(rect, paint);
    }

    private static byte[] Encode(SKImage image, SKEncodedImageFormat format)
    {
        using (image)
        using (var data = image.Encode(format, 95))
        {
            return data.ToArray();
        }
    }
}
