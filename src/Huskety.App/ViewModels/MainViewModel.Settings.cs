using Huskety.App.Resources;
using Huskety.App.ViewModels.Reminders;
using Huskety.App.ViewModels.Settings;
using Huskety.App.ViewModels.Sync;

namespace Huskety.App.ViewModels;

public sealed partial class MainViewModel
{
    public string Title { get; } = Strings.AppTitle;

    public string EmptyStateText { get; } = Strings.EmptyStateText;

    /// <summary>Die App-Einstellungen (Sprache); null, wenn die App ohne sie zusammengesetzt wurde.</summary>
    public SettingsViewModel? Settings { get; }

    /// <summary>Das Abgleich-Symbol im Banner; null, wenn die App ohne Abgleich zusammengesetzt wurde.</summary>
    public SyncIndicatorViewModel? Sync { get; }

    /// <summary>Die Leisten "Erinnerung" im Fenster (Desktop, US-502a); null ohne Meldungen im Fenster (Android).</summary>
    public ReminderBannersViewModel? Reminders { get; init; }

    /// <summary>Die Leiste der verpassten Erinnerungen (Desktop, US-502b); null auf Android.</summary>
    public MissedRemindersViewModel? MissedReminders { get; init; }

    /// <summary>Wahr, wenn das Zahnrad etwas oeffnen kann.</summary>
    public bool HasSettings => Settings is not null;

    /// <summary>Schmal unten die Tab-Leiste; ueber offenen App-Einstellungen wirken ihre Tabs nicht, sie verschwindet dann.</summary>
    public bool ShowTabBar => IsNarrow && Settings is not { IsOpen: true };

    private SettingsViewModel? AttachSettings(SettingsViewModel? settings)
    {
        if (settings is not null)
        {
            settings.PropertyChanged += (_, args) =>
            {
                if (args.PropertyName == nameof(SettingsViewModel.IsOpen))
                {
                    OnPropertyChanged(nameof(ShowTabBar));
                }
            };
        }

        return settings;
    }
}
