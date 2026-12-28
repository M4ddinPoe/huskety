namespace Huskety.App.Application.Reminders;

/// <summary>Eine verpasste Erinnerung: was die Oberflaeche zeigt, und die gespeicherte Wanduhrzeit, unter der sie gemerkt wird.</summary>
public sealed record MissedReminderDto(ReminderNoticeDto Notice, DateTime LocalAt);
