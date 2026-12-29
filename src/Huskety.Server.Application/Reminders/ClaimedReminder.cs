namespace Huskety.Server.Application.Reminders;

/// <summary>
/// Eine Zustellung, die diese Instanz eben uebernommen hat, mit dem aktuellen Stand der Aufgabe und der ntfy-Anbindung.
/// </summary>
/// <param name="Key">Schluessel der Zustellung.</param>
/// <param name="Attempts">Nummer dieses Versuchs, ab 1.</param>
/// <param name="OwnerId">Konto der Aufgabe.</param>
/// <param name="Title">Aktueller Titel der Aufgabe.</param>
/// <param name="CurrentReminderAt">Aktuelle Erinnerung der Aufgabe, kann inzwischen eine andere sein.</param>
/// <param name="Open">Die Aufgabe ist weder erledigt noch im Papierkorb und das Konto ist nicht gesperrt.</param>
/// <param name="TimeZone">Zeitzone des Kontos.</param>
/// <param name="Ntfy">ntfy-Anbindung des Kontos, <c>null</c>, wenn es keine mehr gibt.</param>
public sealed record ClaimedReminder(
    ReminderKey Key,
    int Attempts,
    Guid OwnerId,
    string Title,
    DateTime? CurrentReminderAt,
    bool Open,
    string? TimeZone,
    ReminderNtfy? Ntfy);
