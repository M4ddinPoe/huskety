namespace Huskety.Server.Application.Reminders;

/// <summary>Ergebnis eines Versuchs. <paramref name="Error"/> ist der Problem-Type bei <see cref="ReminderResult.Failed"/>.</summary>
public sealed record ReminderOutcome(ReminderKey Key, Guid OwnerId, ReminderResult Result, string? Error = null);
