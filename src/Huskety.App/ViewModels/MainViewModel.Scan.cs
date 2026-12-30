using Huskety.App.ViewModels.Scan;

namespace Huskety.App.ViewModels;

/// <summary>Die Seite "Zettel scannen" (US-603c) schliesst sich wie "Heute" und der Papierkorb mit Listen aus.</summary>
public sealed partial class MainViewModel
{
    private readonly ScanViewModel? _scan;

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
}
