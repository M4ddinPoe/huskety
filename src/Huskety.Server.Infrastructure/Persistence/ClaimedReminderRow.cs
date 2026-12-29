using Huskety.Server.Application.Reminders;

namespace Huskety.Server.Infrastructure.Persistence;

/// <summary>Zeile aus <see cref="ReminderDeliveryStore.ClaimAsync"/>.</summary>
internal sealed class ClaimedReminderRow
{
    public Guid TaskId { get; init; }

    public DateTime ReminderAt { get; init; }

    public int Attempts { get; init; }

    public Guid OwnerId { get; init; }

    public string Title { get; init; } = string.Empty;

    public DateTime? CurrentReminderAt { get; init; }

    public bool Open { get; init; }

    public string? TimeZone { get; init; }

    public string? Topic { get; init; }

    public string? ServerUrl { get; init; }

    public string? ProtectedToken { get; init; }

    public bool HideTitle { get; init; }

    public ClaimedReminder ToClaimed() => new(
        new ReminderKey(TaskId, ReminderAt),
        Attempts,
        OwnerId,
        Title,
        CurrentReminderAt,
        Open,
        TimeZone,
        Topic is { } topic ? new ReminderNtfy(ServerUrl, topic, ProtectedToken, HideTitle) : null);
}
