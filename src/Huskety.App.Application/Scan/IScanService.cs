namespace Huskety.App.Application.Scan;

/// <summary>Scan eines Zettels (US-603c): Foto vorbereiten, an den Server senden, Vorschlaege zurueckgeben. Gespeichert wird nichts.</summary>
public interface IScanService
{
    /// <summary>
    /// Prueft vor der Aufnahme, ob ein Scan moeglich ist: angemeldet, Server erreichbar und ein KI-Zugang gilt.
    /// <see cref="ScanStatus.Success"/>, wenn ja.
    /// </summary>
    Task<ScanStatus> CheckAsync(CancellationToken cancellationToken);

    /// <summary>
    /// Bereitet <paramref name="photo"/> vor und sendet es. Das vorbereitete Bild liegt nur im Speicher und wird danach
    /// geleert, auch bei Fehler oder Abbruch. Ein Abbruch ueber das Token endet mit <see cref="OperationCanceledException"/>.
    /// </summary>
    Task<ScanOutcome> ScanAsync(byte[] photo, CancellationToken cancellationToken);
}
