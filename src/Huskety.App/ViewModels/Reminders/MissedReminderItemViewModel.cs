using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Huskety.App.Application.Reminders;
using Huskety.App.Reminders;

namespace Huskety.App.ViewModels.Reminders;

/// <summary>Eine Aufgabe im Flyout "Verpasste Erinnerungen": abhaken oder oeffnen.</summary>
public sealed partial class MissedReminderItemViewModel : ObservableObject
{
    private readonly ReminderNoticeDto _notice;
    private readonly Func<MissedReminderItemViewModel, Task> _complete;

    [ObservableProperty]
    private bool _isCompleted;

    /// <summary>Wahr, wenn das Abhaken nicht gespeichert werden konnte.</summary>
    [ObservableProperty]
    private bool _saveFailed;

    public MissedReminderItemViewModel(
        ReminderNoticeDto notice, Func<MissedReminderItemViewModel, Task> complete, Action<MissedReminderItemViewModel> open)
    {
        _notice = notice;
        _complete = complete;
        OpenCommand = new RelayCommand(() => open(this));
    }

    public Guid TaskId => _notice.TaskId;

    public Guid ListId => _notice.ListId;

    public string Title => _notice.Title;

    /// <summary>In der Sprache der App gelesen, damit der Eingang nach einem Sprachwechsel richtig heisst.</summary>
    public string ListName => ReminderNotifications.For(_notice).Text;

    public IRelayCommand OpenCommand { get; }

    /// <summary>Speichert das Abhaken lokal; bei einem Fehler springt das Haekchen zurueck und die Aufgabe bleibt stehen.</summary>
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
            await _complete(this);
        }
        catch (Exception)
        {
            IsCompleted = false;
            SaveFailed = true;
        }
    }
}
