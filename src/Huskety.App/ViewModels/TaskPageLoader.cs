using Huskety.App.ViewModels.Lists;
using Huskety.App.ViewModels.Tasks;
using Huskety.App.ViewModels.Today;

namespace Huskety.App.ViewModels;

/// <summary>
/// Laedt die Aufgaben der gewaehlten Liste oder einer Aufgabe aus "Heute". Scheitert das Speichern eines Notizentwurfs,
/// kehrt es zu der Ansicht zurueck, zu der der Entwurf gehoert.
/// </summary>
internal sealed class TaskPageLoader(ListsViewModel lists, TasksViewModel tasks, TodayViewModel? today)
{
    private Guid? _shownId;
    private bool _shownFromToday;
    private bool _reverting;

    public async Task ShowSelectedAsync()
    {
        if (_reverting)
        {
            return;
        }

        var selected = lists.Selected;
        var result = await tasks.ShowAsync(selected?.Id, selected?.Name ?? string.Empty);
        if (result == ShowResult.Superseded || lists.Selected?.Id != selected?.Id)
        {
            return;
        }

        if (result == ShowResult.Shown)
        {
            (_shownId, _shownFromToday) = (selected?.Id, false);
            return;
        }

        RevertShown();
    }

    /// <summary>Oeffnet die Details; die Liste der Aufgabe wird im Hintergrund geladen, damit Notiz und Termine bearbeitbar sind.</summary>
    public async Task OpenFromTodayAsync(TodayItemViewModel item)
    {
        var result = await tasks.ShowAsync(item.ListId, item.ListName);
        if (result == ShowResult.Superseded || today is not { IsSelected: true })
        {
            return;
        }

        if (result == ShowResult.FlushFailed)
        {
            RevertShown();
            return;
        }

        (_shownId, _shownFromToday) = (null, true);
        if (!tasks.SelectTask(item.Id))
        {
            // Die Aufgabe wurde inzwischen geloescht oder verschoben: "Heute" neu laden, damit der veraltete Eintrag verschwindet.
            today.Refresh();
        }
    }

    private void RevertShown()
    {
        _reverting = true;
        lists.Selected = lists.AllLists.FirstOrDefault(list => list.Id == _shownId);
        _reverting = false;
        if (today is not null)
        {
            today.IsSelected = _shownFromToday;
        }
    }
}
