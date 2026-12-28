namespace Huskety.App.Application.Reminders;

/// <summary>
/// Die zu setzenden Alarme: je Erinnerung einer, dazu ein Alarm zum erneuten Planen (<paramref name="ReplanAt"/>), damit auch
/// Erinnerungen jenseits des Planungszeitraums rechtzeitig gesetzt werden, wenn die App lange nicht laeuft.
/// </summary>
public sealed record AlarmPlan(IReadOnlyList<PlannedReminderDto> Reminders, DateTimeOffset ReplanAt);
