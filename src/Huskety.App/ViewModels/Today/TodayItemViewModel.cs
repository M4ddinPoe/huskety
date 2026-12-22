using System.Globalization;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Huskety.App.Application.Tasks;
using Huskety.App.Application.Today;
using Huskety.App.Resources;

namespace Huskety.App.ViewModels.Today;

/// <summary>Eine Zeile der Ansicht "Heute": Aufgabe mit Listenname und Faelligkeit; abhaken blendet sie aus.</summary>
public sealed partial class TodayItemViewModel(TodayTaskDto task, ITaskService service, Func<TodayItemViewModel, Task> completed)
    : ObservableObject
{
    [ObservableProperty]
    private bool _isCompleted;

    /// <summary>Wahr, wenn das Abhaken nicht gespeichert werden konnte.</summary>
    [ObservableProperty]
    private bool _saveFailed;

    public Guid Id { get; } = task.Id;

    public string Title { get; } = task.Title;

    /// <summary>Der Eingang heisst in der Oberflaeche immer wie in der Sprache des Nutzers, nicht wie gespeichert.</summary>
    public string ListName { get; } = task.ListIsInbox ? Strings.Inbox : task.ListName;

    public string DueText { get; } = Format(task.DueDate, task.DueTime);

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

    private static string Format(DateOnly date, TimeOnly? time)
    {
        var text = date.ToString("d", CultureInfo.CurrentCulture);
        return time is { } clock ? $"{text} {clock.ToString("t", CultureInfo.CurrentCulture)}" : text;
    }
}
