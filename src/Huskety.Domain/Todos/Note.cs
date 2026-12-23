namespace Huskety.Domain.Todos;

/// <summary>Die Notiz zu einer Aufgabe.</summary>
public sealed record Note(
    Guid Id,
    DateTimeOffset CreatedAt,
    Guid TaskId,
    Stamped<string> Text,
    Stamped<bool> Deleted)
{
    public static Note Create(Guid taskId, string text, TimeProvider time)
    {
        var now = time.GetUtcNow();
        return new(EntityId.New(time), now, taskId, new(text, now), new(false, now));
    }

    /// <summary>Setzt den Text; eine zuvor geloeschte Notiz wird dabei wieder sichtbar.</summary>
    public Note Edit(string text, DateTimeOffset now) => this with
    {
        Text = Text.Set(text, now),
        Deleted = Deleted.Value ? Deleted.Set(false, now) : Deleted,
    };

    public Note MarkDeleted(DateTimeOffset now) => this with { Deleted = Deleted.Set(true, now) };

    /// <summary>Loescht den Text endgueltig; die Notiz bleibt nur als Loeschmarkierung bestehen.</summary>
    public Note Purge(DateTimeOffset now) => this with { Text = Text.Set(string.Empty, now), Deleted = Deleted.Set(true, now) };
}
