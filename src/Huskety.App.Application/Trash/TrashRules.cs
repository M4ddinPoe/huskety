using Huskety.Domain.Todos;

namespace Huskety.App.Application.Trash;

/// <summary>Wann etwas im Papierkorb liegt und wann es endgueltig verfaellt.</summary>
internal static class TrashRules
{
    /// <summary>So lange bleibt Geloeschtes im Papierkorb.</summary>
    public static readonly TimeSpan Retention = TimeSpan.FromDays(30);

    public static bool ListInTrash(TodoList list) => list.Deleted.Value && !list.IsPurged && !list.IsInbox;

    public static bool IsExpired(Stamped<bool> deleted, DateTimeOffset now) => deleted.UpdatedAt + Retention <= now;
}
