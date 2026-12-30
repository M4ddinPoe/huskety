using Huskety.App.ViewModels.Lists;
using Huskety.App.ViewModels.Scan;
using Huskety.App.ViewModels.Tasks;

namespace Huskety.App.ViewModels;

/// <summary>Die Seite "Zettel scannen" (US-603c) schliesst sich wie "Heute" und der Papierkorb mit Listen aus.</summary>
public sealed partial class MainViewModel
{
    private readonly ScanViewModel? _scan;

    /// <summary>Die zuletzt geoeffnete Liste; bleibt gemerkt, auch wenn danach "Heute" oder der Scan gezeigt wird.</summary>
    private Guid? _lastOpenedListId;

    /// <summary>Zettel scannen; null, wenn der Kopf keine Foto-Quelle hat.</summary>
    public ScanViewModel? Scan
    {
        get => _scan;
        init
        {
            _scan = value;
            AttachScan(value);
        }
    }

    public bool HasScan => Scan is not null;

    public bool ShowScan => IsScanShown;

    private bool IsScanShown => Scan is { IsSelected: true };

    private void AttachScan(ScanViewModel? scan)
    {
        if (scan is null)
        {
            return;
        }

        Lists.Scan = scan;
        AttachScanTargets(scan);
        scan.TasksAdded += () => _ = ShowRemoteChangesAsync();
        scan.PropertyChanged += (_, args) =>
        {
            if (args.PropertyName == nameof(ScanViewModel.IsSelected))
            {
                NotifyShown();
            }
        };
        scan.SelectRequested += () =>
        {
            // Ein zweiter Start auf der offenen Seite darf den laufenden Scan nicht abbrechen.
            if (scan.IsSelected)
            {
                return;
            }

            CloseDetails();
            DeselectSmartViews();
            scan.IsSelected = true;
            Lists.Selected = null;
        };
    }

    /// <summary>Ziellisten der Pruefansicht (US-604): Vorgabe ist die zuletzt geoeffnete Liste, sonst der Eingang.</summary>
    private void AttachScanTargets(ScanViewModel scan)
    {
        Lists.PropertyChanged += (_, args) =>
        {
            if (args.PropertyName == nameof(ListsViewModel.Selected) && Lists.Selected is { } opened)
            {
                _lastOpenedListId = opened.Id;
                UpdateScanTargets(scan);
            }
        };
        Lists.Reloaded += () => UpdateScanTargets(scan);
        UpdateScanTargets(scan);
    }

    private void UpdateScanTargets(ScanViewModel scan) =>
        scan.SetTargets(Lists.AllLists.Select(list => new MoveTarget(list.Id, list.Name)), _lastOpenedListId, Lists.Inbox?.Id);
}
