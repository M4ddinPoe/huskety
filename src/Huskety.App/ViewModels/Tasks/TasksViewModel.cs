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

    /// <summary>Wahr, wenn das Anlegen scheiterte; der eingetippte Titel bleibt im Eingabefeld erhalten.</summary>
    [ObservableProperty]
    private bool _addFailed;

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
        AddFailed = false;
        var (tasks, failed) = await LoadAsync(listId);
        if (generation != _generation)
        {
            return;
        }

        LoadFailed = failed;

        var known = Items.Select(item => item.Id).ToHashSet();
        foreach (var task in tasks.Where(task => known.Add(task.Id)))
        {
            Items.Add(Create(task, listId.GetValueOrDefault()));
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
        AddFailed = false;
        var task = await TryAddAsync(listId, title);
        if (task is null)
        {
            AddFailed = _listId == listId;
            return;
        }

        if (_listId != listId)
        {
            await ReportCountAsync(listId);
            return;
        }

        if (NewTitle == title)
        {
            NewTitle = string.Empty;
        }

        if (!Contains(task.Id))
        {
            Items.Add(Create(task, listId));
        }

        Changed();
    }

    private async Task<TaskDto?> TryAddAsync(Guid listId, string title)
    {
        try
        {
            return await service.AddAsync(listId, title, CancellationToken.None);
        }
        catch (Exception)
        {
            return null;
        }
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

    private TaskItemViewModel Create(TaskDto task, Guid listId) => new(task, service, item => RemoveAsync(item, listId));

    private async Task RemoveAsync(TaskItemViewModel item, Guid listId)
    {
        if (_listId != listId)
        {
            await ReportCountAsync(listId);
            return;
        }

        var shown = Items.FirstOrDefault(other => other.Id == item.Id);
        if (shown is not null)
        {
            Items.Remove(shown);
        }

        Changed();
    }

    /// <summary>Meldet den gespeicherten Stand einer Liste, die nicht mehr angezeigt wird.</summary>
    private async Task ReportCountAsync(Guid listId)
    {
        try
        {
            var tasks = await service.GetTasksAsync(listId, CancellationToken.None);
            CountChanged?.Invoke(listId, tasks.Count);
        }
        catch (Exception)
        {
            // Der Zaehler bleibt bis zum naechsten Laden der Liste unveraendert.
        }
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
