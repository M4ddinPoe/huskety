using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Huskety.App.Application.Tasks;
using Huskety.App.Application.Today;
using Huskety.App.Resources;
using Huskety.App.ViewModels.Tasks;

namespace Huskety.App.ViewModels.Today;

/// <summary>Eine Zeile der Ansicht "Heute": Aufgabe mit Listenname und Faelligkeit; abhaken blendet sie aus.</summary>
public sealed partial class TodayItemViewModel(
    TodayTaskDto task, ITaskService service, Func<TodayItemViewModel, Task> completed, TimeProvider? clock = null)
    : ObservableObject
{
    [ObservableProperty]
    private bool _isCompleted;

    /// <summary>Wahr, wenn das Abhaken nicht gespeichert werden konnte.</summary>
    [ObservableProperty]
    private bool _saveFailed;

    /// <summary>Wahr, solange die Details dieser Aufgabe angezeigt werden.</summary>
    [ObservableProperty]
    private bool _isSelected;

    public Guid Id { get; } = task.Id;

    public Guid ListId { get; } = task.ListId;

    public string Title { get; } = task.Title;

    /// <summary>Der Eingang heisst in der Oberflaeche immer wie in der Sprache des Nutzers, nicht wie gespeichert.</summary>
    public string ListName { get; } = task.ListIsInbox ? Strings.Inbox : task.ListName;

    /// <summary>Die Uhrzeit von heute; leer ohne Uhrzeit oder wenn die Aufgabe ueberfaellig ist.</summary>
    public string TimeText { get; } = !task.IsOverdue && task.DueTime is { } time ? DueTexts.Clock(time) : string.Empty;

    /// <summary>Z. B. "Seit gestern"; leer, solange die Aufgabe nicht ueberfaellig ist.</summary>
    public string OverdueText { get; } = task.IsOverdue
        ? DueTexts.Overdue(task.DueDate, task.DueTime, DueTexts.Today(clock ?? TimeProvider.System))
        : string.Empty;

    public bool HasNote { get; } = task.HasNote;

    public bool IsOverdue { get; } = task.IsOverdue;

    /// <summary>Speichert das Abhaken zuerst lokal; bei einem Fehler springt das Haekchen zurueck und die Aufgabe bleibt sichtbar.</summary>
    [RelayCommand]
    private async Task ToggleAsync()
    {
        if (!IsCompleted)
        {
            return;
        }

        SaveFailed = false;
        try
        {
            await service.SetCompletedAsync(Id, true, CancellationToken.None);
        }
        catch (Exception)
        {
            IsCompleted = false;
            SaveFailed = true;
            return;
        }

        await completed(this);
    }
}
