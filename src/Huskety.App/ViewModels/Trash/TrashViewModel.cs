using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Huskety.App.Application.Trash;
using Huskety.App.Resources;

namespace Huskety.App.ViewModels.Trash;

/// <summary>
/// Der Papierkorb: geloeschte Aufgaben und Listen ansehen, zurueckholen oder endgueltig loeschen.
/// Endgueltiges Loeschen und Leeren fragen vorher nach.
/// </summary>
public sealed partial class TrashViewModel(ITrashService service) : ObservableObject
{
    private int _generation;
    private Func<Task>? _confirmed;

    [ObservableProperty]
    private bool _isSelected;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsEmpty))]
    private bool _loadFailed;

    /// <summary>Wahr, wenn die letzte Aktion scheiterte.</summary>
    [ObservableProperty]
    private bool _actionFailed;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsConfirming))]
    private string _confirmText = string.Empty;

    public string Title { get; } = Strings.TrashTitle;

    public ObservableCollection<TrashItemViewModel> Tasks { get; } = [];

    public ObservableCollection<TrashItemViewModel> Lists { get; } = [];

    public int Count => Tasks.Count + Lists.Count;

    public bool HasTasks => Tasks.Count > 0;

    public bool HasLists => Lists.Count > 0;

    public bool IsEmpty => Count == 0 && !LoadFailed;

    public bool IsConfirming => ConfirmText.Length > 0;

    /// <summary>Wird ausgeloest, wenn der Nutzer den Papierkorb waehlt.</summary>
    public event Action? SelectRequested;

    /// <summary>Wird ausgeloest, wenn etwas zurueckgeholt wurde; Listen und "Heute" muessen dann neu laden.</summary>
    public event Action? Restored;

    /// <summary>Raeumt beim App-Start auf, was laenger als 30 Tage im Papierkorb liegt, und laedt den Inhalt.</summary>
    public async Task InitializeAsync()
    {
        var purgeFailed = false;
        try
        {
            await service.PurgeExpiredAsync(CancellationToken.None);
        }
        catch (Exception)
        {
            purgeFailed = true;
        }

        await ReloadAsync();
        if (purgeFailed)
        {
            ActionFailed = true;
        }
    }

    public async Task ReloadAsync()
    {
        var generation = ++_generation;
        var failed = false;
        TrashDto trash;
        try
        {
            trash = await service.GetTrashAsync(CancellationToken.None);
        }
        catch (Exception)
        {
            trash = new TrashDto([], []);
            failed = true;
        }

        if (generation == _generation)
        {
            LoadFailed = failed;
            Replace(Tasks, trash.Tasks.Select(task => new TrashItemViewModel(task)));
            Replace(Lists, trash.Lists.Select(list => new TrashItemViewModel(list)));
            OnPropertyChanged(nameof(Count));
            OnPropertyChanged(nameof(HasTasks));
            OnPropertyChanged(nameof(HasLists));
            OnPropertyChanged(nameof(IsEmpty));
            EmptyTrashCommand.NotifyCanExecuteChanged();
        }
    }

    [RelayCommand]
    private void Select() => SelectRequested?.Invoke();

    [RelayCommand]
    private Task RestoreAsync(TrashItemViewModel item) =>
        RunAsync(() => item.IsList ? service.RestoreListAsync(item.Id, CancellationToken.None) : service.RestoreTaskAsync(item.Id, CancellationToken.None), true);

    [RelayCommand]
    private void DeleteForever(TrashItemViewModel item) =>
        Ask(
            Strings.Format(nameof(Strings.TrashConfirmDelete), item.Title),
            () => item.IsList ? service.DeleteListPermanentlyAsync(item.Id, CancellationToken.None) : service.DeleteTaskPermanentlyAsync(item.Id, CancellationToken.None));

    [RelayCommand(CanExecute = nameof(CanEmpty))]
    private void EmptyTrash() => Ask(Strings.TrashConfirmEmpty, () => service.EmptyAsync(CancellationToken.None));

    [RelayCommand]
    private async Task ConfirmAsync()
    {
        var action = _confirmed;
        CancelConfirm();
        if (action is not null)
        {
            await RunAsync(action, false);
        }
    }

    [RelayCommand]
    private void CancelConfirm()
    {
        _confirmed = null;
        ConfirmText = string.Empty;
    }

    private bool CanEmpty() => Count > 0;

    private void Ask(string text, Func<Task> action)
    {
        _confirmed = action;
        ConfirmText = text;
    }

    private async Task RunAsync(Func<Task> action, bool restores)
    {
        ActionFailed = false;
        try
        {
            await action();
        }
        catch (Exception)
        {
            ActionFailed = true;
        }

        await ReloadAsync();
        if (restores && !ActionFailed)
        {
            Restored?.Invoke();
        }
    }

    private static void Replace(ObservableCollection<TrashItemViewModel> target, IEnumerable<TrashItemViewModel> items)
    {
        target.Clear();
        foreach (var item in items)
        {
            target.Add(item);
        }
    }
}
