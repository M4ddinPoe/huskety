namespace Huskety.App.Application.Sync;

/// <summary>
/// Ein Lauf des Abgleichs im Hintergrund (US-504, Android): Mit Konto wird abgeglichen, danach werden die Alarme neu geplant,
/// damit an anderen Geraeten angelegte Erinnerungen ankommen. Ohne Konto wird nur neu geplant.
/// </summary>
public interface IBackgroundSync
{
    /// <summary>
    /// Scheitert der Abgleich (offline, abgelaufene Anmeldung, Serverfehler), wird das protokolliert und trotzdem neu geplant;
    /// der Fehler wird nicht weitergeworfen. Nach einem Abbruch ueber <paramref name="cancellationToken"/> wird nicht mehr neu
    /// geplant, der Abbruch kommt als <see cref="OperationCanceledException"/>.
    /// </summary>
    Task RunAsync(CancellationToken cancellationToken);
}
