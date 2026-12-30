namespace Huskety.App.Application.Abstractions;

/// <summary>
/// Woher das Foto fuer einen Scan kommt, umgesetzt vom Kopf: Android mit Kamera (System-Intent, ohne Berechtigung) und
/// Photo Picker, der Desktop mit einer Dateiauswahl. Aufrufe kommen vom UI-Thread.
/// </summary>
public interface IScanPhotoSource
{
    /// <summary>Wahr, wenn das Geraet ein Foto aufnehmen kann (Android); sonst gibt es nur die Bildauswahl.</summary>
    bool CanTakePhoto { get; }

    /// <summary>Nimmt ein Foto auf; <c>null</c>, wenn der Nutzer abbricht.</summary>
    /// <exception cref="ScanPhotoUnavailableException">Keine Kamera-App vorhanden.</exception>
    /// <exception cref="ScanImageException">Das Foto ist nicht lesbar oder zu gross.</exception>
    Task<ScanPhoto?> TakePhotoAsync(CancellationToken cancellationToken);

    /// <summary>Laesst den Nutzer ein Bild waehlen; <c>null</c>, wenn er abbricht.</summary>
    /// <exception cref="ScanPhotoUnavailableException">Keine App zur Bildauswahl vorhanden.</exception>
    /// <exception cref="ScanImageException">Das Bild ist nicht lesbar oder zu gross.</exception>
    Task<ScanPhoto?> PickImageAsync(CancellationToken cancellationToken);
}
