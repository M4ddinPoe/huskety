using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace Huskety.App.ViewModels.Tasks;

/// <summary>Erledigte Aufgaben stehen unten in einem einklappbaren Bereich; je Liste wird der Zustand gemerkt.</summary>
public sealed partial class TasksViewModel
{
    private TaskSections? _sections;

    /// <summary>Offene und erledigte Zeilen getrennt; die Gesamtliste bleibt <see cref="Items"/>.</summary>
    public TaskSections Sections => _sections ??= new(Items);

    /// <summary>Wahr, wenn der Bereich der erledigten Aufgaben aufgeklappt ist (Standard: eingeklappt).</summary>
    [ObservableProperty]
    private bool _completedExpanded;

    /// <summary>Wahr, wenn das Auf- oder Zuklappen nicht gespeichert werden konnte.</summary>
    [ObservableProperty]
    private bool _completedFailed;

    private async Task<bool> ReadCompletedExpandedAsync(Guid? listId)
    {
        if (listId is not { } id)
        {
            return false;
        }

        try
        {
            return await service.GetCompletedExpandedAsync(id, CancellationToken.None);
        }
        catch (Exception)
        {
            return false;
        }
    }

    /// <summary>Klappt den Bereich der erledigten Aufgaben auf oder zu und merkt sich den Zustand fuer diese Liste.</summary>
    [RelayCommand]
    private async Task ToggleCompletedAsync()
    {
        if (_listId is not { } listId)
        {
            return;
        }

        var expanded = !CompletedExpanded;
        CompletedFailed = false;
        CompletedExpanded = expanded;
        try
        {
            await service.SetCompletedExpandedAsync(listId, expanded, CancellationToken.None);
        }
        catch (Exception)
        {
            // Die Anzeige bleibt wie gewaehlt; nur das Merken ist gescheitert.
            CompletedFailed = _listId == listId;
        }
    }

    /// <summary>
    /// Setzt eine offene Zeile (per Ziehen) an die Stelle <paramref name="openIndex"/> unter den offenen Zeilen;
    /// erledigte Zeilen behalten ihre Stelle in der eigenen Reihenfolge.
    /// </summary>
    public async Task ReorderOpenAsync(TaskItemViewModel item, int openIndex)
    {
        var open = Sections.Open;
        if (open.Count == 0 || !open.Contains(item))
        {
            return;
        }

        var anchor = open[Math.Clamp(openIndex, 0, open.Count - 1)];
        await ReorderAsync(item, Items.IndexOf(anchor));
    }
}
