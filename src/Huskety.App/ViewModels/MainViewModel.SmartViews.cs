using Huskety.App.ViewModels.Today;
using Huskety.App.ViewModels.Trash;

namespace Huskety.App.ViewModels;

public sealed partial class MainViewModel
{
    private void AttachToday()
    {
        if (Today is not { } today)
        {
            return;
        }

        Lists.Today = today;
        Tasks.CountChanged += (_, _) => _ = today.ReloadAsync();
        today.PropertyChanged += (_, args) =>
        {
            if (args.PropertyName == nameof(TodayViewModel.IsSelected))
            {
                NotifyShown();
            }
        };
        today.SelectRequested += () =>
        {
            DeselectSmartViews();
            today.IsSelected = true;
            Lists.Selected = null;
            _ = today.ReloadAsync();
        };
    }

    private void AttachTrash()
    {
        if (Trash is not { } trash)
        {
            return;
        }

        Lists.Trash = trash;
        Lists.Reloaded += () => _ = trash.ReloadAsync();
        Tasks.CountChanged += (_, _) => _ = trash.ReloadAsync();
        trash.Restored += () =>
        {
            Lists.LoadCommand.Execute(null);
            _ = Today?.ReloadAsync();
        };
        trash.PropertyChanged += (_, args) =>
        {
            if (args.PropertyName == nameof(TrashViewModel.IsSelected))
            {
                NotifyShown();
            }
        };
        trash.SelectRequested += () =>
        {
            DeselectSmartViews();
            trash.IsSelected = true;
            Lists.Selected = null;
            _ = trash.ReloadAsync();
        };
    }

    /// <summary>Liste, "Heute" und Papierkorb schliessen sich aus.</summary>
    private void DeselectSmartViews()
    {
        if (Today is { } today)
        {
            today.IsSelected = false;
        }

        if (Trash is { } trash)
        {
            trash.IsSelected = false;
        }
    }
}
