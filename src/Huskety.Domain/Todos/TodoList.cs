using System.Security.Cryptography;
using System.Text;

namespace Huskety.Domain.Todos;

/// <summary>Eine Aufgabenliste. Jedes syncbare Feld traegt seinen eigenen Aenderungszeitpunkt.</summary>
public sealed record TodoList(
    Guid Id,
    DateTimeOffset CreatedAt,
    Stamped<string> Title,
    Stamped<long> SortOrder,
    Stamped<bool> Deleted,
    Stamped<string> Color,
    Stamped<string> Icon,
    Stamped<Guid?> FolderId,
    Stamped<TaskSort> Sort,
    Stamped<bool> CompletedExpanded)
{
    private static readonly Guid _inboxId = InboxIdFor(LocalUser.Id);

    /// <summary>
    /// Der Eingang ist ueber seine feste Kennung bestimmt. Die Liste selbst wird wie jede andere gespeichert und
    /// synchronisiert, der Marker aber nicht als eigenes Feld; so kann er bei konkurrierenden Geraeten nicht verloren gehen.
    /// </summary>
    public bool IsInbox => Id == _inboxId;

    /// <summary>Farbe (Hex, z. B. <c>#2E9E6A</c>) fuer Listen, die noch keine eigene haben.</summary>
    public const string DefaultColor = "#7F91A5";

    /// <summary>Symbolname (Lucide) fuer Listen, die noch kein eigenes haben.</summary>
    public const string DefaultIcon = "List";

    public static TodoList Create(string title, long sortOrder, string color, string icon, TimeProvider time)
    {
        var now = time.GetUtcNow();
        return new(
            EntityId.New(time), now, new(title, now), new(sortOrder, now), new(false, now), new(color, now), new(icon, now), new(null, now),
            new(TaskSort.Manual, now), new(false, now));
    }

    public static TodoList Create(string title, long sortOrder, TimeProvider time) =>
        Create(title, sortOrder, DefaultColor, DefaultIcon, time);

    /// <summary>
    /// Kennung des Eingangs eines Nutzers. Sie ist aus der Nutzerkennung abgeleitet, damit jedes Geraet
    /// denselben Eingang anlegt und der Sync keine doppelten Eingaenge erzeugt.
    /// </summary>
    public static Guid InboxIdFor(Guid userId)
    {
        var hash = SHA256.HashData(Encoding.UTF8.GetBytes("huskety-inbox:" + userId.ToString("D")));
        return new Guid(hash.AsSpan(0, 16));
    }

    /// <summary>Der Eingang: eine feste Liste, die sich nicht aendern, verschieben oder loeschen laesst.</summary>
    public static TodoList CreateInbox(Guid userId, TimeProvider time)
    {
        var now = time.GetUtcNow();
        return new(
            InboxIdFor(userId), now, new("Inbox", now), new(0, now), new(false, now),
            new(DefaultColor, now), new("Inbox", now), new(null, now), new(TaskSort.Manual, now),
            new(false, now));
    }

    public TodoList Rename(string title, DateTimeOffset now) => this with { Title = Title.Set(title, now) };

    public TodoList Recolor(string color, DateTimeOffset now) => this with { Color = Color.Set(color, now) };

    public TodoList ChangeIcon(string icon, DateTimeOffset now) => this with { Icon = Icon.Set(icon, now) };

    public TodoList MoveTo(long sortOrder, DateTimeOffset now) => this with { SortOrder = SortOrder.Set(sortOrder, now) };

    /// <summary>Legt die Liste in einen Ordner oder (mit <c>null</c>) auf die oberste Ebene.</summary>
    public TodoList MoveToFolder(Guid? folderId, DateTimeOffset now) => this with { FolderId = FolderId.Set(folderId, now) };

    /// <summary>Stellt die Anzeigereihenfolge der Aufgaben um; die eigene Reihenfolge der Aufgaben bleibt erhalten.</summary>
    public TodoList SetSort(TaskSort sort, DateTimeOffset now) => this with { Sort = Sort.Set(sort, now) };

    /// <summary>Merkt, ob der Bereich der erledigten Aufgaben dieser Liste aufgeklappt ist.</summary>
    public TodoList SetCompletedExpanded(bool expanded, DateTimeOffset now) =>
        this with { CompletedExpanded = CompletedExpanded.Set(expanded, now) };

    public TodoList MarkDeleted(DateTimeOffset now) => this with { Deleted = Deleted.Set(true, now) };

    public TodoList Restore(DateTimeOffset now) => this with { Deleted = Deleted.Set(false, now) };

    /// <summary>Endgueltig geloescht: nur die Markierung bleibt fuer den Sync, der Name ist leer.</summary>
    public bool IsPurged => Deleted.Value && Title.Value.Length == 0;

    /// <summary>Loescht den Inhalt endgueltig und behaelt die Loeschmarkierung, damit andere Geraete das Loeschen erfahren.</summary>
    public TodoList Purge(DateTimeOffset now) => this with { Title = Title.Set(string.Empty, now) };
}
