using Huskety.Domain.Todos;

namespace Huskety.App.Application.Trash;

/// <summary>Wann etwas im Papierkorb liegt und wann es endgueltig verfaellt.</summary>
internal static class TrashRules
{
    /// <summary>So lange bleibt Geloeschtes im Papierkorb.</summary>
    public static readonly TimeSpan Retention = TimeSpan.FromDays(30);

    /// <summary>
    /// Die Aufgabe wurde zusammen mit ihrer Liste geloescht (gleicher Loeschzeitpunkt) und kommt mit ihr zurueck.
    /// Einzeln vorher geloeschte Aufgaben gehoeren nicht dazu.
    /// </summary>
    public static bool IsCascadedWith(TodoTask task, TodoList list) =>
        task.ListId.Value == list.Id && task.Deleted.Value && !task.IsPurged
        && list.Deleted.Value && task.Deleted.UpdatedAt == list.Deleted.UpdatedAt;

    public static bool ListInTrash(TodoList list) => list.Deleted.Value && !list.IsPurged && !list.IsInbox;

    public static bool IsExpired(Stamped<bool> deleted, DateTimeOffset now) => deleted.UpdatedAt + Retention <= now;
}
