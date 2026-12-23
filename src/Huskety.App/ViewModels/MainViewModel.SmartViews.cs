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
        Tasks.Mutated += () => _ = today.ReloadAsync();
        today.OpenRequested += item => _ = _loader.OpenFromTodayAsync(item);
        today.Completed += id =>
        {
            if (Tasks.Selected?.Id == id)
            {
                Tasks.Selected = null;
            }
        };
        today.PropertyChanged += (_, args) =>
        {
            if (args.PropertyName == nameof(TodayViewModel.IsSelected))
            {
                NotifyShown();
            }
        };
        today.SelectRequested += () =>
        {
            CloseDetails();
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
        Lists.Reloaded += () => ReloadTrashIfShown(trash);
        Tasks.CountChanged += (_, _) => ReloadTrashIfShown(trash);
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
            CloseDetails();
            DeselectSmartViews();
            trash.IsSelected = true;
            Lists.Selected = null;
            _ = trash.ReloadAsync();
        };
    }

    /// <summary>Der Papierkorb laedt beim Oeffnen neu; solange er nicht gezeigt wird, kostet eine Aenderung nichts.</summary>
    private static void ReloadTrashIfShown(TrashViewModel trash)
    {
        if (trash.IsSelected)
        {
            _ = trash.ReloadAsync();
        }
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
