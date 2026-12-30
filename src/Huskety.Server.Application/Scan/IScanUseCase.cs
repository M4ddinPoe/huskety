namespace Huskety.Server.Application.Scan;

/// <summary>Macht aus einem Foto eines Zettels Aufgabenvorschlaege (US-603a). Gespeichert wird dabei nichts.</summary>
public interface IScanUseCase
{
    /// <summary>
    /// Prueft das Bild, nutzt den fuer das Konto geltenden KI-Anbieter und liest dessen Antwort. Das Bild bleibt im
    /// Speicher, weder Bild noch erkannter Text werden geloggt.
    /// </summary>
    Task<ScanResult> ScanAsync(Guid userId, ReadOnlyMemory<byte> image, CancellationToken cancellationToken);
}
