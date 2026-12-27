namespace Huskety.Domain.Todos;

/// <summary>Eine Aufgabe. Wiederholung ist im Modell vorgesehen, wird aber noch nicht ausgewertet.</summary>
public sealed record TodoTask(
    Guid Id,
    DateTimeOffset CreatedAt,
    Stamped<Guid> ListId,
    Stamped<string> Title,
    Stamped<DateOnly?> DueDate,
    Stamped<TimeOnly?> DueTime,
    Stamped<bool> Completed,
    Stamped<Recurrence> Repeat,
    Stamped<long> SortOrder,
    Stamped<bool> Deleted,
    Stamped<string> Note,
    Stamped<DateTime?> ReminderAt)
{
    public static TodoTask Create(Guid listId, string title, long sortOrder, TimeProvider time)
    {
        var now = time.GetUtcNow();
        return new(
            EntityId.New(time),
            now,
            new(listId, now),
            new(title, now),
            new(null, now),
            new(null, now),
            new(false, now),
            new(Recurrence.None, now),
            new(sortOrder, now),
            new(false, now),
            new(string.Empty, now),
            new(null, now));
    }

    /// <summary>Ob die Aufgabe eine nicht leere Notiz hat.</summary>
    public bool HasNote => !string.IsNullOrWhiteSpace(Note.Value);

    /// <summary>Setzt die Notiz; ein leerer Text entfernt sie. Ein unveraenderter Text behaelt seinen Zeitstempel.</summary>
    public TodoTask SetNote(string text, DateTimeOffset now) =>
        Note.Value == text ? this : this with { Note = Note.Set(text, now) };

    /// <summary>
    /// Setzt die Erinnerung als festen Zeitpunkt in Wanduhrzeit ohne Zeitzone (9 Uhr bleibt 9 Uhr); <c>null</c> entfernt sie.
    /// Aendert sich spaeter die Faelligkeit, bleibt die Erinnerung, wo sie ist.
    /// </summary>
    public TodoTask SetReminder(DateTime? at, DateTimeOffset now) =>
        ReminderAt.Value == at ? this : this with { ReminderAt = ReminderAt.Set(at, now) };

    public TodoTask Rename(string title, DateTimeOffset now) => this with { Title = Title.Set(title, now) };

    /// <summary>
    /// Setzt die Faelligkeit als Tag mit freiwilliger Uhrzeit. Beides ist Wanduhrzeit ohne Zeitzone:
    /// 9 Uhr bleibt 9 Uhr. Ohne Tag gibt es keine Uhrzeit. Nur geaenderte Felder werden neu gestempelt.
    /// </summary>
    public TodoTask SetDue(DateOnly? date, TimeOnly? time, DateTimeOffset now)
    {
        var clock = date is null ? null : time;
        return this with
        {
            DueDate = DueDate.Value == date ? DueDate : DueDate.Set(date, now),
            DueTime = DueTime.Value == clock ? DueTime : DueTime.Set(clock, now),
        };
    }

    /// <summary>
    /// Ueberfaellig ist eine offene Aufgabe ohne Uhrzeit ab dem Folgetag, mit Uhrzeit ab dieser Uhrzeit.
    /// <paramref name="localNow"/> ist die aktuelle Wanduhrzeit des Geraets.
    /// </summary>
    public bool IsOverdue(DateTime localNow)
    {
        if (Completed.Value || DueDate.Value is not { } date)
        {
            return false;
        }

        return DueTime.Value is { } clock
            ? date.ToDateTime(clock) <= localNow
            : date < DateOnly.FromDateTime(localNow);
    }

    public TodoTask SetCompleted(bool completed, DateTimeOffset now) => this with { Completed = Completed.Set(completed, now) };

    public TodoTask SetRepeat(Recurrence repeat, DateTimeOffset now) => this with { Repeat = Repeat.Set(repeat, now) };

    /// <summary>Verschiebt die Aufgabe in eine andere Liste, an die Stelle <paramref name="sortOrder"/> (z. B. ans Ende).</summary>
    public TodoTask MoveToList(Guid listId, long sortOrder, DateTimeOffset now) =>
        this with { ListId = ListId.Set(listId, now), SortOrder = SortOrder.Set(sortOrder, now) };

    /// <summary>Setzt die Aufgabe an eine andere Stelle der eigenen Reihenfolge derselben Liste.</summary>
    public TodoTask MoveTo(long sortOrder, DateTimeOffset now) => this with { SortOrder = SortOrder.Set(sortOrder, now) };

    public TodoTask MarkDeleted(DateTimeOffset now) => this with { Deleted = Deleted.Set(true, now) };

    public TodoTask Restore(DateTimeOffset now) => this with { Deleted = Deleted.Set(false, now) };

    /// <summary>Endgueltig geloescht: nur die Markierung bleibt fuer den Sync, der Titel ist leer.</summary>
    public bool IsPurged => Deleted.Value && Title.Value.Length == 0;

    /// <summary>
    /// Loescht den Inhalt endgueltig (Titel, Notiz, Erinnerung) und behaelt die Loeschmarkierung,
    /// damit andere Geraete das Loeschen erfahren.
    /// </summary>
    public TodoTask Purge(DateTimeOffset now) =>
        this with { Title = Title.Set(string.Empty, now), Note = Note.Set(string.Empty, now), ReminderAt = ReminderAt.Set(null, now) };
}
