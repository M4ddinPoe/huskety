namespace Huskety.App.Application.Abstractions;

/// <summary>
/// Ein Foto fuer den Scan im Speicher. <see cref="Dispose"/> leert den Speicher und entfernt eine Kopie im Cache der App
/// (das Kamerafoto unter Android). Vom Nutzer gewaehlte Bilder sind keine Kopie und bleiben unberuehrt.
/// </summary>
public sealed class ScanPhoto : IDisposable
{
    /// <summary>Groessere Dateien werden gar nicht erst gelesen; auch Fotos aktueller Kameras liegen weit darunter.</summary>
    public const long MaxBytes = 40L * 1024 * 1024;

    private readonly Action? _release;
    private bool _disposed;

    /// <param name="bytes">Die Bilddatei.</param>
    /// <param name="release">Entfernt die Kopie im Cache; <c>null</c>, wenn es keine gibt.</param>
    public ScanPhoto(byte[] bytes, Action? release = null)
    {
        ArgumentNullException.ThrowIfNull(bytes);
        Bytes = bytes;
        _release = release;
    }

    public byte[] Bytes { get; }

    /// <summary>
    /// Liest ein Foto vollstaendig in den Speicher, aber nie mehr als <see cref="MaxBytes"/>. Scheitert das Lesen, wird
    /// <paramref name="release"/> sofort aufgerufen.
    /// </summary>
    /// <exception cref="ScanImageException">Das Foto ist groesser als <see cref="MaxBytes"/>.</exception>
    public static async Task<ScanPhoto> ReadAsync(Stream stream, Action? release, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(stream);
        using var buffer = new MemoryStream();
        var chunk = new byte[81920];
        try
        {
            int read;
            while ((read = await stream.ReadAsync(chunk, cancellationToken)) > 0)
            {
                if (buffer.Length + read > MaxBytes)
                {
                    throw new ScanImageException(ScanImageError.TooLarge);
                }

                buffer.Write(chunk, 0, read);
            }

            return new ScanPhoto(buffer.ToArray(), release);
        }
        catch
        {
            // Ohne Foto gibt es niemanden, der es spaeter freigibt: die Kopie im Cache gleich entfernen.
            release?.Invoke();
            throw;
        }
        finally
        {
            Array.Clear(chunk);
            Array.Clear(buffer.GetBuffer());
        }
    }

    public void Dispose()
    {
        if (_disposed)
        {
            return;
        }

        _disposed = true;
        Array.Clear(Bytes);
        _release?.Invoke();
    }
}
