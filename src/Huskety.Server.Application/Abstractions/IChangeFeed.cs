namespace Huskety.Server.Application.Abstractions;

/// <summary>Meldet neu gespeicherte Aenderungen je Konto, sobald ihre Transaktion abgeschlossen ist (Live-Aktualisierung, US-408).</summary>
public interface IChangeFeed
{
    /// <summary>
    /// Beginnt sofort mit dem Sammeln, also vor dem Lesen des aktuellen Stands: So geht keine Meldung dazwischen verloren.
    /// </summary>
    IChangeSubscription Subscribe(Guid ownerId);
}
