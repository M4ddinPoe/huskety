namespace Huskety.Server.Application.Reminders;

/// <summary>Eine offene Aufgabe mit Erinnerung, die noch keine Zustellung hat. <c>TimeZone</c> ist die des Kontos.</summary>
public sealed record ReminderCandidate(ReminderKey Key, string? TimeZone);
