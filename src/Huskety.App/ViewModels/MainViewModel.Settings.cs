using Huskety.App.Resources;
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

    /// <summary>Wahr, wenn das Zahnrad etwas oeffnen kann.</summary>
    public bool HasSettings => Settings is not null;
}
