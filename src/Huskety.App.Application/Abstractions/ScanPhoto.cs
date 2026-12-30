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
