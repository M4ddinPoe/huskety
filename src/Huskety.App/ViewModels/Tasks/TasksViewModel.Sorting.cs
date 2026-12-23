using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace Huskety.App.ViewModels.Tasks;

/// <summary>Sortierung der Liste: eigene Reihenfolge (Ziehen) oder nach Datum (Ziehen gesperrt).</summary>
public sealed partial class TasksViewModel
{
    /// <summary>Wahr, wenn die Liste nach Datum statt in eigener Reihenfolge angezeigt wird.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(CanReorder))]
    private bool _sortByDate;

    /// <summary>Wahr, wenn das Umschalten oder Umordnen nicht gespeichert werden konnte.</summary>
    [ObservableProperty]
    private bool _sortFailed;

    /// <summary>Ziehen ist nur in der eigenen Reihenfolge moeglich; nach Datum sind die Ziehgriffe gesperrt.</summary>
    public bool CanReorder => !SortByDate && !LoadFailed;

    partial void OnLoadFailedChanged(bool value) => OnPropertyChanged(nameof(CanReorder));

    private async Task<bool> ReadSortAsync(Guid? listId)
    {
        if (listId is not { } id)
        {
            return false;
        }

        try
        {
            return await service.GetSortByDateAsync(id, CancellationToken.None);
        }
        catch (Exception)
        {
            SortFailed = _listId == id;
            return false;
        }
    }

    /// <summary>Schaltet zwischen eigener Reihenfolge und Datum um. Die eigene Reihenfolge bleibt dabei unveraendert.</summary>
    [RelayCommand(AllowConcurrentExecutions = false)]
    private async Task ToggleSortAsync()
    {
        if (_listId is not { } listId || LoadFailed)
        {
            return;
        }

        var byDate = !SortByDate;
        SortFailed = false;
        if (!await FlushNotesAsync())
        {
            SortFailed = true;
            return;
        }

        if (!await PersistSortAsync(listId, byDate) || _listId != listId)
        {
            return;
        }

        if (await ApplyLoadAsync(listId, ++_generation) == ShowResult.FlushFailed)
        {
            // Anzeige und Speicherstand muessen uebereinstimmen: Umschalten zuruecknehmen.
            await PersistSortAsync(listId, !byDate);
            SortFailed = true;
            return;
        }

        SortByDate = byDate;
    }

    private async Task<bool> PersistSortAsync(Guid listId, bool byDate)
    {
        OnMutation(true, listId);
        try
        {
            await service.SetSortByDateAsync(listId, byDate, CancellationToken.None);
            return true;
        }
        catch (Exception)
        {
            SortFailed = _listId == listId;
            return false;
        }
        finally
        {
            OnMutation(false, listId);
        }
    }

    /// <summary>Setzt eine Zeile (per Ziehen) an die Stelle <paramref name="newIndex"/> unter den uebrigen Zeilen.</summary>
    public async Task ReorderAsync(TaskItemViewModel item, int newIndex)
    {
        if (!CanReorder || _listId is not { } listId || Items.IndexOf(item) < 0)
        {
            return;
        }

        var target = Math.Clamp(newIndex, 0, Items.Count - 1);
        if (target == Items.IndexOf(item))
        {
            return;
        }

        SortFailed = false;
        OnMutation(true, listId);
        try
        {
            await service.ReorderAsync(item.Id, target, CancellationToken.None);
            MoveRow(item, listId, target);
        }
        catch (Exception)
        {
            SortFailed = _listId == listId;
        }
        finally
        {
            OnMutation(false, listId);
        }
    }

    private void MoveRow(TaskItemViewModel item, Guid listId, int target)
    {
        var from = Items.IndexOf(item);
        if (_listId == listId && from >= 0)
        {
            Items.Move(from, Math.Min(target, Items.Count - 1));
        }
    }

    /// <summary>
    /// Ordnet die vorhandenen Zeilen nach dem gespeicherten Stand neu (nach Datum), ohne sie neu aufzubauen;
    /// offene Notizen und Eingaben bleiben erhalten. Ohne Datumssortierung passiert nichts.
    /// </summary>
    public async Task ResortAsync()
    {
        if (!SortByDate || _listId is not { } listId)
        {
            return;
        }

        var (tasks, failed) = await LoadAsync(listId);
        if (failed || !SortByDate || _listId != listId)
        {
            return;
        }

        var position = 0;
        foreach (var task in tasks)
        {
            var index = Items.ToList().FindIndex(item => item.Id == task.Id);
            if (index < 0)
            {
                continue;
            }

            if (index != position)
            {
                Items.Move(index, position);
            }

            position++;
        }
    }
}
