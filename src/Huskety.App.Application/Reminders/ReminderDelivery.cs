namespace Huskety.App.Application.Reminders;

/// <summary>Ergebnis von <see cref="ReminderNotices.DeliverAsync"/>: die gemeldeten Erinnerungen und der erste Fehler, falls einer auftrat.</summary>
internal sealed record ReminderDelivery(IReadOnlyList<PlannedReminderDto> Delivered, Exception? FirstFailure);
