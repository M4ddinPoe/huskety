using SkiaSharp;

namespace Huskety.App.Infrastructure.Scan;

/// <summary>Uebersetzt die EXIF-Ausrichtung in die Abbildung, die das gespeicherte Bild aufrecht zeichnet.</summary>
internal static class ScanOrientation
{
    /// <summary>Bei diesen Ausrichtungen liegt das Bild quer zur Anzeige, Breite und Hoehe tauschen.</summary>
    public static bool SwapsSides(SKEncodedOrigin origin) => origin is
        SKEncodedOrigin.LeftTop or SKEncodedOrigin.RightTop or SKEncodedOrigin.RightBottom or SKEncodedOrigin.LeftBottom;

    /// <summary>
    /// Abbildung vom gespeicherten Bild (Breite <paramref name="w"/>, Hoehe <paramref name="h"/>) auf das aufrechte.
    /// Reihenfolge der Werte: x' = a * x + b * y + c, y' = d * x + e * y + f.
    /// </summary>
    public static SKMatrix Matrix(SKEncodedOrigin origin, float w, float h) => origin switch
    {
        SKEncodedOrigin.TopRight => new SKMatrix(-1, 0, w, 0, 1, 0, 0, 0, 1),
        SKEncodedOrigin.BottomRight => new SKMatrix(-1, 0, w, 0, -1, h, 0, 0, 1),
        SKEncodedOrigin.BottomLeft => new SKMatrix(1, 0, 0, 0, -1, h, 0, 0, 1),
        SKEncodedOrigin.LeftTop => new SKMatrix(0, 1, 0, 1, 0, 0, 0, 0, 1),
        SKEncodedOrigin.RightTop => new SKMatrix(0, -1, h, 1, 0, 0, 0, 0, 1),
        SKEncodedOrigin.RightBottom => new SKMatrix(0, -1, h, -1, 0, w, 0, 0, 1),
        SKEncodedOrigin.LeftBottom => new SKMatrix(0, 1, 0, -1, 0, w, 0, 0, 1),
        _ => SKMatrix.Identity,
    };
}
