namespace Huskety.Server.Application.Reminders;

/// <summary>Stellt faellige Erinnerungen per ntfy zu. Laeuft regelmaessig im Hintergrund, auf jeder Instanz.</summary>
public interface IReminderDeliveryUseCase
{
    /// <summary>
    /// Ein Durchgang: legt Zustellungen fuer faellige Erinnerungen an und sendet alle anstehenden Versuche.
    /// <paramref name="hiddenTitleText"/> ersetzt den Aufgabentitel, wenn das Konto ihn verbergen will.
    /// </summary>
    Task RunAsync(string hiddenTitleText, CancellationToken cancellationToken);
}
