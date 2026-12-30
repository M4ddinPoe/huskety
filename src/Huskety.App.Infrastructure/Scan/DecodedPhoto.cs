using SkiaSharp;

namespace Huskety.App.Infrastructure.Scan;

/// <summary>Gelesene Pixel wie gespeichert, ihre EXIF-Ausrichtung und die Groesse des aufrechten Ergebnisses.</summary>
internal readonly record struct DecodedPhoto(SKBitmap Bitmap, SKEncodedOrigin Origin, SKSizeI Target);
