using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Huskety.App.Application.Reminders;
using Huskety.App.Application.Tasks;
using Huskety.App.Resources;

namespace Huskety.App.ViewModels.Reminders;

/// <summary>
/// Die Leiste "3 verpasste Erinnerungen" mit dem Flyout der Aufgaben (Desktop, US-502b). Wird einmal im Kopf angelegt, liest nur
/// beim ersten <see cref="AttachAsync"/> und uebersteht so den Neuaufbau nach einem Sprachwechsel. Nur aus dem UI-Thread benutzen.
/// </summary>
public sealed partial class MissedRemindersViewModel : ObservableObject
{
    private readonly Action<Guid, Guid> _openTask;
    private ITaskService? _tasks;
    private Func<Task>? _refresh;
    private bool _attached;

    /// <param name="openTask">Oeffnet eine Aufgabe (Liste, Aufgabe); ohne Angabe <see cref="App.OpenTask"/>.</param>
    public MissedRemindersViewModel(Action<Guid, Guid>? openTask = null)
    {
        _openTask = openTask ?? App.OpenTask;
    }

    /// <summary>Bittet die Ansicht, das Flyout zu schliessen (Aufgabe geoeffnet oder keine mehr uebrig).</summary>
    public event EventHandler? CloseRequested;

    public ObservableCollection<MissedReminderItemViewModel> Items { get; } = [];

    public bool HasAny => Items.Count > 0;

    /// <summary>Z. B. "3 verpasste Erinnerungen".</summary>
    public string CountText => Items.Count == 1
        ? Strings.MissedRemindersOne
        : Strings.Format(nameof(Strings.MissedRemindersMany), Items.Count);

    /// <summary>
    /// Nimmt die Dienste des aktuellen Aufbaus. Beim ersten Aufruf liest er die verpassten Erinnerungen, zeigt sie und merkt sie
    /// danach als gemeldet. Ein Lesefehler zeigt keine Leiste; die Erinnerungen bleiben fuer den naechsten Start ungemerkt.
    /// </summary>
    /// <param name="missed">Die verpassten Erinnerungen.</param>
    /// <param name="tasks">Zum Abhaken.</param>
    /// <param name="refresh">Laedt die Ansichten nach dem Abhaken neu.</param>
    public async Task AttachAsync(IMissedReminders missed, ITaskService tasks, Func<Task> refresh)
    {
        ArgumentNullException.ThrowIfNull(missed);
        _tasks = tasks;
        _refresh = refresh;
        if (_attached)
        {
            return;
        }

        _attached = true;
        try
        {
            var found = await missed.FindAsync(CancellationToken.None);
            foreach (var reminder in found)
            {
                Items.Add(new MissedReminderItemViewModel(reminder.Notice, CompleteAsync, Open));
            }

            Changed();
            await missed.MarkShownAsync(found, CancellationToken.None);
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            // Lesefehler der lokalen Datenbank: Ohne Merken erscheinen die Erinnerungen beim naechsten Start erneut.
        }
    }

    /// <summary>Schliesst die Leiste, ohne etwas abzuhaken.</summary>
    [RelayCommand]
    private void Dismiss()
    {
        Items.Clear();
        Changed();
    }

    /// <summary>Hakt ab und nimmt die Aufgabe aus dem Flyout; gibt es sie nicht mehr, verschwindet sie nur.</summary>
    private async Task CompleteAsync(MissedReminderItemViewModel item)
    {
        var tasks = _tasks ?? throw new InvalidOperationException("AttachAsync wurde nicht aufgerufen.");
        try
        {
            await tasks.SetCompletedAsync(item.TaskId, true, CancellationToken.None);
        }
        catch (KeyNotFoundException)
        {
            // Inzwischen endgueltig entfernt: nichts mehr abzuhaken.
        }

        Remove(item);
        if (_refresh is { } refresh)
        {
            await refresh();
        }
    }

    /// <summary>Oeffnet nur, solange die Aufgabe noch im Flyout steht; ein zweiter Klick oeffnet nicht noch einmal.</summary>
    private void Open(MissedReminderItemViewModel item)
    {
        if (!Items.Contains(item))
        {
            return;
        }

        Remove(item);
        CloseRequested?.Invoke(this, EventArgs.Empty);
        _openTask(item.ListId, item.TaskId);
    }

    private void Remove(MissedReminderItemViewModel item)
    {
        Items.Remove(item);
        Changed();
    }

    private void Changed()
    {
        OnPropertyChanged(nameof(HasAny));
        OnPropertyChanged(nameof(CountText));
        if (Items.Count == 0)
        {
            CloseRequested?.Invoke(this, EventArgs.Empty);
        }
    }
}
