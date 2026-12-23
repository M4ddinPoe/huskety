using Huskety.Domain.Todos;

namespace Huskety.App.Application.Tasks;

/// <summary>Die beiden Anzeigereihenfolgen einer Liste. Die eigene Reihenfolge ist immer der Gleichstand der Datumssortierung.</summary>
internal static class TaskOrder
{
    public static List<TodoTask> Manual(IEnumerable<TodoTask> tasks) =>
        tasks
            .OrderBy(task => task.SortOrder.Value)
            .ThenBy(task => task.CreatedAt)
            .ThenBy(task => task.Id)
            .ToList();

    /// <summary>
    /// Aufsteigend nach Faelligkeitstag, am selben Tag Aufgaben ohne Uhrzeit zuerst, dann nach Uhrzeit.
    /// Aufgaben ohne Datum folgen am Ende in eigener Reihenfolge. Erledigte Aufgaben werden wie offene
    /// nach ihrem Datum einsortiert.
    /// </summary>
    public static List<TodoTask> ByDate(IEnumerable<TodoTask> tasks) =>
        Manual(tasks)
            .OrderBy(task => task.DueDate.Value is null)
            .ThenBy(task => task.DueDate.Value)
            .ThenBy(task => task.DueTime.Value is not null)
            .ThenBy(task => task.DueTime.Value)
            .ToList();
}
