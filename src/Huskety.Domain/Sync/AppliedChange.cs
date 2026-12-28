namespace Huskety.Domain.Sync;

/// <summary>Merkt sich die Id einer gesendeten Aenderung (30 Tage), damit eine wiederholte Sendung ignoriert wird.</summary>
public sealed class AppliedChange
{
    private AppliedChange()
    {
    }

    public Guid ChangeId { get; private set; }

    public Guid OwnerId { get; private set; }

    public DateTimeOffset AppliedAt { get; private set; }

    /// <summary>Der vom Server begrenzte Zeitstempel, falls er den gesendeten ersetzt hat (sonst <c>null</c>).</summary>
    public DateTimeOffset? ClampedAt { get; private set; }

    public static AppliedChange Create(Guid changeId, Guid ownerId, DateTimeOffset appliedAt, DateTimeOffset? clampedAt = null) => new()
    {
        ChangeId = changeId,
        OwnerId = ownerId,
        AppliedAt = appliedAt,
        ClampedAt = clampedAt,
    };
}
