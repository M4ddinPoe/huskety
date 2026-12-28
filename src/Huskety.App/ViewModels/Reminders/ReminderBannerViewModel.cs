using CommunityToolkit.Mvvm.Input;
using Huskety.App.Application.Reminders;
using Huskety.App.Reminders;

namespace Huskety.App.ViewModels.Reminders;

/// <summary>Eine Leiste "Erinnerung" im Fenster: Aufgabentitel, Listenname, "Oeffnen" und "Schliessen".</summary>
public sealed class ReminderBannerViewModel
{
    private readonly ReminderNoticeDto _notice;

    public ReminderBannerViewModel(ReminderNoticeDto notice, Action<ReminderBannerViewModel> open, Action<ReminderBannerViewModel> close)
    {
        _notice = notice;
        OpenCommand = new RelayCommand(() => open(this));
        CloseCommand = new RelayCommand(() => close(this));
    }

    public Guid TaskId => _notice.TaskId;

    public Guid ListId => _notice.ListId;

    public string Title => _notice.Title;

    /// <summary>In der Sprache der App gelesen, damit der Eingang nach einem Sprachwechsel richtig heisst.</summary>
    public string ListName => ReminderNotifications.For(_notice).Text;

    public IRelayCommand OpenCommand { get; }

    public IRelayCommand CloseCommand { get; }
}
