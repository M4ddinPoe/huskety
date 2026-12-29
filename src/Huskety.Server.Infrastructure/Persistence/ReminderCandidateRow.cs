namespace Huskety.Server.Infrastructure.Persistence;

/// <summary>Zeile aus <see cref="ReminderDeliveryStore.FindCandidatesAsync"/>.</summary>
internal sealed class ReminderCandidateRow
{
    public Guid TaskId { get; init; }

    public DateTime ReminderAt { get; init; }

    public string? TimeZone { get; init; }
}
