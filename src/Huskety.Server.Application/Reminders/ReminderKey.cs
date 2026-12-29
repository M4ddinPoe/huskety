namespace Huskety.Server.Application.Reminders;

/// <summary>Eindeutiger Schluessel einer Zustellung: Aufgabe und lokale Erinnerungszeit.</summary>
public sealed record ReminderKey(Guid TaskId, DateTime ReminderAt);
