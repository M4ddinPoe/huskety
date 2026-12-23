using System.Globalization;
using Huskety.App.Application.Trash;
using Huskety.App.Resources;

namespace Huskety.App.ViewModels.Trash;

/// <summary>Eine Zeile des Papierkorbs: geloeschte Aufgabe oder Liste mit Herkunft und Loeschdatum.</summary>
public sealed class TrashItemViewModel
{
    public TrashItemViewModel(TrashTaskDto task)
    {
        Id = task.Id;
        IsList = false;
        Title = task.Title;
        var origin = task.ListIsInbox ? Strings.Inbox : task.ListName;
        Detail = $"{origin} · {DeletedText(task.DeletedAt)}";
    }

    public TrashItemViewModel(TrashListDto list)
    {
        Id = list.Id;
        IsList = true;
        Title = list.Name;
        Detail = $"{Strings.Format(nameof(Strings.TrashListTaskCount), list.TaskCount)} · {DeletedText(list.DeletedAt)}";
    }

    public Guid Id { get; }

    public bool IsList { get; }

    public string Title { get; }

    public string Detail { get; }

    private static string DeletedText(DateTimeOffset deletedAt) =>
        Strings.Format(nameof(Strings.TrashDeletedOn), deletedAt.ToLocalTime().ToString("d", CultureInfo.CurrentCulture));
}
