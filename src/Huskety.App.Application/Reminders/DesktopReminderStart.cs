namespace Huskety.App.Application.Reminders;

/// <summary>Start der App; einmal im Kopf festgehalten, damit er den Neuaufbau der Dienste (Sprachwechsel) uebersteht.</summary>
internal sealed record DesktopReminderStart(DateTimeOffset StartedAt);
