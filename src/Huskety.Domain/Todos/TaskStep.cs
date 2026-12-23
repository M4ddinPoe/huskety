namespace Huskety.Domain.Todos;

/// <summary>Ein Teilschritt (Unteraufgabe) einer Aufgabe.</summary>
public sealed record TaskStep(
    Guid Id,
    DateTimeOffset CreatedAt,
    Guid TaskId,
    Stamped<string> Title,
    Stamped<bool> Completed,
    Stamped<long> SortOrder,
    Stamped<bool> Deleted)
{
    public static TaskStep Create(Guid taskId, string title, long sortOrder, TimeProvider time)
    {
        var now = time.GetUtcNow();
        return new(EntityId.New(time), now, taskId, new(title, now), new(false, now), new(sortOrder, now), new(false, now));
    }

    public TaskStep Rename(string title, DateTimeOffset now) => this with { Title = Title.Set(title, now) };

    public TaskStep SetCompleted(bool completed, DateTimeOffset now) => this with { Completed = Completed.Set(completed, now) };

    public TaskStep MarkDeleted(DateTimeOffset now) => this with { Deleted = Deleted.Set(true, now) };

    /// <summary>Loescht den Titel endgueltig; der Schritt bleibt nur als Loeschmarkierung bestehen.</summary>
    public TaskStep Purge(DateTimeOffset now) => this with { Title = Title.Set(string.Empty, now), Deleted = Deleted.Set(true, now) };
}
