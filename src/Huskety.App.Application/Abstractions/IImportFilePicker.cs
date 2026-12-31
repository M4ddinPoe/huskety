namespace Huskety.App.Application.Abstractions;

/// <summary>Waehlt eine Exportdatei ueber die Dateiauswahl des Systems (US-702b). Aufrufe kommen vom UI-Thread.</summary>
public interface IImportFilePicker
{
    /// <summary>
    /// Oeffnet die Dateiauswahl und liest die gewaehlte Datei, hoechstens <paramref name="maxBytes"/> + 1 Bytes: so erkennt der
    /// Aufrufer eine zu grosse Datei, ohne sie ganz zu laden. <c>null</c>, wenn der Nutzer abbricht.
    /// </summary>
    /// <exception cref="IOException">Die Dateiauswahl ist nicht verfuegbar oder die Datei liess sich nicht lesen.</exception>
    Task<byte[]?> PickAsync(int maxBytes, CancellationToken cancellationToken);
}
