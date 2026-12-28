using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Huskety.App.Application.Lists;
using Huskety.App.Resources;

namespace Huskety.App.ViewModels.Lists;

/// <summary>Listenuebersicht: Listen und Ordner anlegen, auswaehlen, von Hand umsortieren.</summary>
public sealed partial class ListsViewModel(IListService service, IFolderService folderService) : ObservableObject
{
    private readonly List<Dictionary<Guid, int>> _pendingCounts = [];

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(AddCommand))]
    private string _newName = string.Empty;

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(AddFolderCommand))]
    private string _newFolderName = string.Empty;

    [ObservableProperty]
    private ListItemViewModel? _selected;

    [ObservableProperty]
    private ListEditorViewModel? _editor;

    /// <summary>Der Eingang: immer vorhanden, steht ueber den Ordnern und laesst sich nicht aendern.</summary>
    [ObservableProperty]
    private ListItemViewModel? _inbox;

    /// <summary>Listen der obersten Ebene (ohne Ordner).</summary>
    public ObservableCollection<ListItemViewModel> Items { get; } = [];

    public ObservableCollection<FolderItemViewModel> Folders { get; } = [];

    public bool IsEmpty => Inbox is null && Items.Count == 0 && Folders.Count == 0;

    public bool HasNoSelection => Selected is null;

    /// <summary>Alle Listen samt Eingang (Ziele fuer das Verschieben von Aufgaben).</summary>
    public IEnumerable<ListItemViewModel> AllLists
    {
        get
        {
            var grouped = Items.Concat(Folders.SelectMany(folder => folder.Lists));
            return Inbox is null ? grouped : grouped.Prepend(Inbox);
        }
    }

    /// <summary>Wird nach jedem Neuaufbau der Listen ausgeloest.</summary>
    public event Action? Reloaded;

    /// <summary>Verschiebt <paramref name="item"/> an die Position <paramref name="index"/> innerhalb seiner Gruppe; die Auswahl bleibt.</summary>
    public async Task MoveToAsync(ListItemViewModel item, int index)
    {
        await service.MoveAsync(item.Id, index, CancellationToken.None);
        await ReloadAsync(Selected?.Id);
    }

    [RelayCommand]
    private Task LoadAsync() => ReloadAsync(null);

    /// <summary>Laedt die Listen neu und waehlt <paramref name="select"/> wieder aus.</summary>
    public Task RestoreAsync(Guid? select) => ReloadAsync(select);

    [RelayCommand(CanExecute = nameof(CanAdd))]
    private async Task AddAsync()
    {
        var created = await service.CreateAsync(NewName, CancellationToken.None);
        NewName = string.Empty;
        await ReloadAsync(created.Id);
    }

    [RelayCommand(CanExecute = nameof(CanAddFolder))]
    private async Task AddFolderAsync()
    {
        await folderService.CreateAsync(NewFolderName, CancellationToken.None);
        NewFolderName = string.Empty;
        await ReloadAsync(Selected?.Id);
    }

    [RelayCommand]
    private void Select(ListItemViewModel item) => Selected = item;

    [RelayCommand]
    private Task MoveUpAsync(ListItemViewModel item) => MoveToAsync(item, GroupOf(item).IndexOf(item) - 1);

    [RelayCommand]
    private Task MoveDownAsync(ListItemViewModel item) => MoveToAsync(item, GroupOf(item).IndexOf(item) + 1);

    partial void OnSelectedChanged(ListItemViewModel? oldValue, ListItemViewModel? newValue)
    {
        if (oldValue is not null)
        {
            oldValue.IsSelected = false;
        }

        if (newValue is not null)
        {
            newValue.IsSelected = true;
        }

        Editor = newValue is null or { IsInbox: true } ? null : new ListEditorViewModel(newValue, service, FolderChoices(), MoveToFolderAsync, ReloadAsync);
        OnPropertyChanged(nameof(HasNoSelection));
    }

    partial void OnEditorChanged(ListEditorViewModel? oldValue, ListEditorViewModel? newValue) => oldValue?.Dispose();

    private bool CanAdd() => !string.IsNullOrWhiteSpace(NewName);

    private bool CanAddFolder() => !string.IsNullOrWhiteSpace(NewFolderName);

    private Task MoveToFolderAsync(Guid listId, Guid? folderId) =>
        folderService.MoveListAsync(listId, folderId, CancellationToken.None);

    private ObservableCollection<ListItemViewModel> GroupOf(ListItemViewModel item) =>
        Folders.FirstOrDefault(folder => folder.Id == item.FolderId)?.Lists ?? Items;

    private List<FolderChoice> FolderChoices() =>
        [new(null, Strings.NoFolder), .. Folders.Select(folder => new FolderChoice(folder.Id, folder.Name))];

    /// <summary>Uebernimmt einen neuen Aufgabenzaehler; merkt ihn sich, falls gerade ein Neuaufbau laeuft.</summary>
    public void ApplyCount(Guid listId, int count)
    {
        foreach (var item in AllLists.Where(item => item.Id == listId))
        {
            item.TaskCount = count;
        }

        foreach (var pending in _pendingCounts)
        {
            pending[listId] = count;
        }
    }

    /// <summary>
    /// Laedt die Listen neu, etwa nach Aenderungen anderer Geraete. Die Auswahl wird erst nach dem Laden gelesen: Hat der
    /// Nutzer inzwischen eine andere Liste gewaehlt, bleibt diese gewaehlt.
    /// </summary>
    public Task RefreshAsync() => RebuildAsync(() => Selected?.Id);

    private Task ReloadAsync(Guid? select) => RebuildAsync(() => select);

    private async Task RebuildAsync(Func<Guid?> select)
    {
        var newer = new Dictionary<Guid, int>();
        _pendingCounts.Add(newer);
        try
        {
            var lists = await service.GetListsAsync(CancellationToken.None);
            var folders = await folderService.GetFoldersAsync(CancellationToken.None);
            Rebuild(lists, folders, newer, select());
        }
        finally
        {
            _pendingCounts.Remove(newer);
        }
    }

    private void Rebuild(
        IReadOnlyList<ListDto> lists, IReadOnlyList<FolderDto> folders, Dictionary<Guid, int> newer, Guid? select)
    {
        Inbox = null;
        Items.Clear();
        Folders.Clear();
        foreach (var folder in folders)
        {
            Folders.Add(new FolderItemViewModel(folder, folderService, ReloadAsync));
        }

        foreach (var list in lists)
        {
            var item = new ListItemViewModel(newer.TryGetValue(list.Id, out var count) ? list with { TaskCount = count } : list);
            if (item.IsInbox)
            {
                Inbox = item;
            }
            else
            {
                GroupOf(item).Add(item);
            }
        }

        Selected = AllLists.FirstOrDefault(item => item.Id == select);
        OnPropertyChanged(nameof(IsEmpty));
        Reloaded?.Invoke();
    }
}
