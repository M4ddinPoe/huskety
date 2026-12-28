using Huskety.Domain.Todos;

namespace Huskety.App.Application.Trash;

/// <summary>Wann etwas im Papierkorb liegt und wann es endgueltig verfaellt.</summary>
internal static class TrashRules
{
    /// <summary>So lange bleibt Geloeschtes im Papierkorb.</summary>
    public static readonly TimeSpan Retention = TimeSpan.FromDays(30);

    /// <summary>
    /// Die Aufgabe liegt mit ihrer Liste im Papierkorb: Sie ist selbst nicht geloescht, ihre Liste schon. Reine Leseregel,
    /// das Loeschen einer Liste aendert ihre Aufgaben nicht. Selbst geloeschte Aufgaben gehoeren nicht dazu.
    /// </summary>
    public static bool IsInTrashedList(TodoTask task, TodoList list) =>
        task.ListId.Value == list.Id && !task.Deleted.Value && list.Deleted.Value;

    public static bool ListInTrash(TodoList list) => list.Deleted.Value && !list.IsPurged && !list.IsInbox;

    public static bool IsExpired(Stamped<bool> deleted, DateTimeOffset now) => deleted.UpdatedAt + Retention <= now;
}
