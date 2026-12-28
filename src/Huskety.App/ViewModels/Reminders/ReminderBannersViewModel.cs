using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using Huskety.App.Application.Reminders;

namespace Huskety.App.ViewModels.Reminders;

/// <summary>
/// Die Leisten "Erinnerung" im Fenster (Windows, macOS, Linux ohne Benachrichtigungsdienst). Hoechstens <see cref="MaxVisible"/>
/// stehen untereinander, weitere warten und ruecken nach, sobald eine geschlossen wird. Eine Aufgabe steht hoechstens einmal da.
/// Wird einmal im Kopf angelegt und uebersteht so den Neuaufbau nach einem Sprachwechsel. Nur aus dem UI-Thread benutzen.
/// </summary>
public sealed class ReminderBannersViewModel : ObservableObject
{
    public const int MaxVisible = 3;

    private readonly List<ReminderNoticeDto> _waiting = [];
    private readonly Action<Guid, Guid> _openTask;

    /// <param name="openTask">Oeffnet eine Aufgabe (Liste, Aufgabe); ohne Angabe <see cref="App.OpenTask"/>.</param>
    public ReminderBannersViewModel(Action<Guid, Guid>? openTask = null)
    {
        _openTask = openTask ?? App.OpenTask;
    }

    public ObservableCollection<ReminderBannerViewModel> Visible { get; } = [];

    public bool HasAny => Visible.Count > 0;

    /// <summary>Zahl der wartenden Leisten.</summary>
    public int WaitingCount => _waiting.Count;

    public void Show(ReminderNoticeDto notice)
    {
        ArgumentNullException.ThrowIfNull(notice);
        if (Replace(notice))
        {
            return;
        }

        if (Visible.Count < MaxVisible)
        {
            Add(notice);
            return;
        }

        _waiting.Add(notice);
    }

    /// <summary>Steht die Aufgabe schon da (etwa nach Verschieben), ersetzt die neue Erinnerung die alte an derselben Stelle.</summary>
    private bool Replace(ReminderNoticeDto notice)
    {
        var index = Visible.ToList().FindIndex(banner => banner.TaskId == notice.TaskId);
        if (index >= 0)
        {
            Visible[index] = new ReminderBannerViewModel(notice, Open, Close);
            return true;
        }

        var waitingIndex = _waiting.FindIndex(waiting => waiting.TaskId == notice.TaskId);
        if (waitingIndex < 0)
        {
            return false;
        }

        _waiting[waitingIndex] = notice;
        return true;
    }

    private void Add(ReminderNoticeDto notice)
    {
        Visible.Add(new ReminderBannerViewModel(notice, Open, Close));
        OnPropertyChanged(nameof(HasAny));
    }

    /// <summary>Oeffnet nur, solange die Leiste noch steht; ein zweiter Klick oeffnet nicht noch einmal.</summary>
    private void Open(ReminderBannerViewModel banner)
    {
        if (Remove(banner))
        {
            _openTask(banner.ListId, banner.TaskId);
        }
    }

    private void Close(ReminderBannerViewModel banner) => Remove(banner);

    private bool Remove(ReminderBannerViewModel banner)
    {
        if (!Visible.Remove(banner))
        {
            return false;
        }

        if (_waiting.Count > 0)
        {
            var next = _waiting[0];
            _waiting.RemoveAt(0);
            Add(next);
            return true;
        }

        OnPropertyChanged(nameof(HasAny));
        return true;
    }
}
