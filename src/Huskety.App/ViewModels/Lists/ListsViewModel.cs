using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Huskety.App.Application.Lists;

namespace Huskety.App.ViewModels.Lists;

/// <summary>Listenuebersicht: anlegen, auswaehlen, von Hand umsortieren.</summary>
public sealed partial class ListsViewModel(IListService service) : ObservableObject
{
    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(AddCommand))]
    private string _newName = string.Empty;

    [ObservableProperty]
    private ListItemViewModel? _selected;

    [ObservableProperty]
    private ListEditorViewModel? _editor;

    public ObservableCollection<ListItemViewModel> Items { get; } = [];

    public bool IsEmpty => Items.Count == 0;

    public bool HasNoSelection => Selected is null;

    /// <summary>Verschiebt <paramref name="item"/> an die Position <paramref name="index"/> (z. B. nach Ziehen mit der Maus).</summary>
    public async Task MoveToAsync(ListItemViewModel item, int index)
    {
        await service.MoveAsync(item.Id, index, CancellationToken.None);
        await ReloadAsync(item.Id);
    }

    [RelayCommand]
    private Task LoadAsync() => ReloadAsync(null);

    [RelayCommand(CanExecute = nameof(CanAdd))]
    private async Task AddAsync()
    {
        var created = await service.CreateAsync(NewName, CancellationToken.None);
        NewName = string.Empty;
        await ReloadAsync(created.Id);
    }

    [RelayCommand]
    private Task MoveUpAsync(ListItemViewModel item) => MoveToAsync(item, Items.IndexOf(item) - 1);

    [RelayCommand]
    private Task MoveDownAsync(ListItemViewModel item) => MoveToAsync(item, Items.IndexOf(item) + 1);

    partial void OnSelectedChanged(ListItemViewModel? value)
    {
        Editor = value is null ? null : new ListEditorViewModel(value, service, ReloadAsync);
        OnPropertyChanged(nameof(HasNoSelection));
    }

    private bool CanAdd() => !string.IsNullOrWhiteSpace(NewName);

    private async Task ReloadAsync(Guid? select)
    {
        var lists = await service.GetListsAsync(CancellationToken.None);
        Selected = null;
        Items.Clear();
        foreach (var list in lists)
        {
            Items.Add(new ListItemViewModel(list));
        }

        Selected = Items.FirstOrDefault(item => item.Id == select);
        OnPropertyChanged(nameof(IsEmpty));
    }
}
