using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace Huskety.App.ViewModels.Tasks;

/// <summary>Der aufklappbare Bereich "Faelligkeit und Erinnerung" einer Aufgabe.</summary>
public sealed partial class ScheduleViewModel : ObservableObject
{
    [ObservableProperty]
    private bool _isOpen;

    public ScheduleViewModel(DueViewModel due, ReminderViewModel? reminder)
    {
        Due = due;
        Reminder = reminder;
        if (reminder is not null)
        {
            due.HasDateChanged += has => reminder.HasDueDate = has;
        }
    }

    public DueViewModel Due { get; }

    /// <summary>Null, wenn die Zeile ohne Erinnerungsdienst erzeugt wurde.</summary>
    public ReminderViewModel? Reminder { get; }

    /// <summary>Laedt die Erinnerung fuer die Details.</summary>
    public Task OpenAsync() => IsOpen ? Task.CompletedTask : ToggleOpenAsync();

    [RelayCommand]
    private async Task ToggleOpenAsync()
    {
        if (!IsOpen && Reminder is not null)
        {
            await Reminder.LoadAsync();
        }

        IsOpen = !IsOpen;
    }
}
