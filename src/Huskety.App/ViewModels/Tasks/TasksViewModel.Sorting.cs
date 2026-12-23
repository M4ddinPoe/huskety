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
    public bool CanReorder => !SortByDate && !LoadFailed && !_sortUnknown;

    // Konnte die Sortierung nicht gelesen werden, sortiert der Service evtl. nach Datum: Ziehen bleibt gesperrt.
    private bool _sortUnknown;

    partial void OnLoadFailedChanged(bool value) => OnPropertyChanged(nameof(CanReorder));

    private async Task<bool?> ReadSortAsync(Guid? listId)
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
            return null;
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
        var generation = _generation;
        if (!await FlushNotesAsync())
        {
            SortFailed = generation == _generation && _listId == listId;
            return;
        }

        if (!await PersistSortAsync(listId, byDate) || generation != _generation || _listId != listId)
        {
            return;
        }

        // Die Generation wird erst hier und nur erhoeht, wenn niemand sonst sie bewegt hat:
        // ein neueres ShowAsync (anderes Listenziel) darf nie von diesem Umschalten abgeloest werden.
        var result = await ApplyLoadAsync(listId, ++_generation);
        if (result == ShowResult.FlushFailed)
        {
            // Anzeige und Speicherstand muessen uebereinstimmen: Umschalten zuruecknehmen.
            await PersistSortAsync(listId, !byDate);
            SortFailed = true;
        }
        else if (result == ShowResult.Shown || _listId == listId)
        {
            // Bei Superseded nur, solange dieselbe Liste noch angezeigt wird; eine andere Liste liest ihren Stand selbst.
            SortByDate = byDate;
            _sortUnknown = false;
            OnPropertyChanged(nameof(CanReorder));
        }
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

        var rows = Items.ToDictionary(item => item.Id);
        var position = 0;
        foreach (var task in tasks)
        {
            if (!rows.TryGetValue(task.Id, out var row))
            {
                continue;
            }

            if (!ReferenceEquals(Items[position], row))
            {
                Items.Move(Items.IndexOf(row), position);
            }

            position++;
        }
    }
}
