using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Huskety.App.Application.Tasks;

namespace Huskety.App.ViewModels.Tasks;

/// <summary>Die Aufgaben der gewaehlten Liste. Das Eingabefeld bleibt nach dem Anlegen leer und bereit.</summary>
public sealed partial class TasksViewModel(ITaskService service) : ObservableObject
{
    private Guid? _listId;
    private int _generation;

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(AddCommand))]
    private string _newTitle = string.Empty;

    [ObservableProperty]
    private string _listName = string.Empty;

    /// <summary>Wahr, wenn das Laden der Aufgaben scheiterte; die View zeigt dann einen Fehler statt des Leerzustands.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsEmpty))]
    private bool _loadFailed;

    public ObservableCollection<TaskItemViewModel> Items { get; } = [];

    public bool IsEmpty => Items.Count == 0 && !LoadFailed;

    /// <summary>Wird nach jeder Aenderung mit der neuen Aufgabenzahl der Liste aufgerufen.</summary>
    public event Action<Guid, int>? CountChanged;

    public async Task ShowAsync(Guid? listId, string listName)
    {
        var generation = ++_generation;
        _listId = listId;
        ListName = listName;
        Items.Clear();
        NewTitle = string.Empty;
        LoadFailed = false;
        var (tasks, failed) = await LoadAsync(listId);
        if (generation != _generation)
        {
            return;
        }

        LoadFailed = failed;

        foreach (var task in tasks.Where(task => !Contains(task.Id)))
        {
            Items.Add(Create(task));
        }

        if (failed)
        {
            AddCommand.NotifyCanExecuteChanged();
            return;
        }

        Changed();
    }

    [RelayCommand(CanExecute = nameof(CanAdd))]
    private async Task AddAsync()
    {
        if (_listId is not { } listId)
        {
            return;
        }

        var title = NewTitle;
        var task = await service.AddAsync(listId, title, CancellationToken.None);
        if (_listId != listId)
        {
            return;
        }

        if (NewTitle == title)
        {
            NewTitle = string.Empty;
        }

        if (!Contains(task.Id))
        {
            Items.Add(Create(task));
        }

        Changed();
    }

    private async Task<(IReadOnlyList<TaskDto> Tasks, bool Failed)> LoadAsync(Guid? listId)
    {
        if (listId is not { } id)
        {
            return ([], false);
        }

        try
        {
            return (await service.GetTasksAsync(id, CancellationToken.None), false);
        }
        catch (Exception)
        {
            return ([], true);
        }
    }

    private bool Contains(Guid id) => Items.Any(item => item.Id == id);

    private bool CanAdd() => !string.IsNullOrWhiteSpace(NewTitle) && _listId is not null && !LoadFailed;

    private TaskItemViewModel Create(TaskDto task) => new(task, service, Remove);

    private void Remove(TaskItemViewModel item)
    {
        Items.Remove(item);
        Changed();
    }

    private void Changed()
    {
        OnPropertyChanged(nameof(IsEmpty));
        AddCommand.NotifyCanExecuteChanged();
        if (_listId is { } id)
        {
            CountChanged?.Invoke(id, Items.Count);
        }
    }
}
