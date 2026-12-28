using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Huskety.App.Application.Abstractions;
using Huskety.App.Application.Notes;
using Huskety.App.Application.Reminders;
using Huskety.App.Application.Tasks;

namespace Huskety.App.ViewModels.Tasks;

/// <summary>Die Aufgaben der gewaehlten Liste. Das Eingabefeld bleibt nach dem Anlegen leer und bereit.</summary>
public sealed partial class TasksViewModel(
    ITaskService service,
    INoteService? notes = null,
    IReminderService? reminders = null,
    IDateRecognizer? recognizer = null,
    TimeProvider? clock = null)
    : ObservableObject
{
    private const int _maxLoadAttempts = 5;

    private readonly TaskMutationTracker _mutations = new();
    private readonly TaskCreator _creator = new(service, reminders);
    private Guid? _listId;
    private int _generation;
    private bool _adding;

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(AddCommand))]
    private string _newTitle = string.Empty;

    [ObservableProperty]
    private string _listName = string.Empty;

    /// <summary>Die Aufgabe, deren Details angezeigt werden.</summary>
    [ObservableProperty]
    private TaskItemViewModel? _selected;

    /// <summary>Wahr, wenn das Laden der Aufgaben scheiterte; die View zeigt dann einen Fehler statt des Leerzustands.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsEmpty))]
    private bool _loadFailed;

    /// <summary>Wahr, wenn das Anlegen scheiterte; der eingetippte Titel bleibt im Eingabefeld erhalten.</summary>
    [ObservableProperty]
    private bool _addFailed;

    /// <summary>Aufgehobene Notizfassungen (US-407); ohne Dienst zeigen die Details keinen Hinweis.</summary>
    public INoteVersionService? NoteVersions { get; init; }

    /// <summary>Die erkannte Faelligkeit im eingetippten Titel, sichtbar vor dem Speichern.</summary>
    public DateHintViewModel Hint { get; } = new(recognizer);

    public ObservableCollection<TaskItemViewModel> Items { get; } = [];

    /// <summary>Alle Listen samt Eingang als Ziel fuer das Verschieben.</summary>
    public ObservableCollection<MoveTarget> Targets { get; } = [];

    public bool IsEmpty => Items.Count == 0 && !LoadFailed;

    /// <summary>Wird nach jeder Aenderung mit der neuen Aufgabenzahl der Liste aufgerufen.</summary>
    public event Action<Guid, int>? CountChanged;

    /// <summary>Wird nach jeder abgeschlossenen Aenderung an einer Aufgabe oder ihrer Notiz ausgeloest.</summary>
    public event Action? Mutated;

    /// <summary>
    /// Zeigt die Liste. <see cref="ShowResult.FlushFailed"/>, wenn das Speichern offener Notizen scheiterte
    /// (alte Liste bleibt stehen), <see cref="ShowResult.Superseded"/>, wenn eine neuere Anfrage sie abloeste.
    /// Die Generation wird vor dem ersten await erhoeht.
    /// </summary>
    public async Task<ShowResult> ShowAsync(Guid? listId, string listName)
    {
        var generation = ++_generation;
        var flushed = await FlushNotesAsync();
        if (generation != _generation)
        {
            return ShowResult.Superseded;
        }

        if (!flushed)
        {
            return ShowResult.FlushFailed;
        }

        _listId = listId;
        ListName = listName;
        Selected = null;
        Items.Clear();
        NewTitle = string.Empty;
        LoadFailed = false;
        AddFailed = false;
        SortFailed = false;
        var sortByDate = await ReadSortAsync(listId);
        if (generation != _generation)
        {
            return ShowResult.Superseded;
        }

        var expanded = await ReadCompletedExpandedAsync(listId);
        if (generation != _generation)
        {
            return ShowResult.Superseded;
        }

        CompletedExpanded = expanded ?? false;
        CompletedFailed = expanded is null;
        _sortUnknown = sortByDate is null;
        SortByDate = sortByDate ?? false;
        OnPropertyChanged(nameof(CanReorder));
        return await ApplyLoadAsync(listId, generation);
    }

    /// <summary>
    /// Laedt die Liste erneut, wenn waehrend der Ladung eine Aenderung gestartet oder beendet wurde;
    /// sonst koennte das Ergebnis einen veralteten Stand zeigen (geloeschte Aufgabe, alter Titel oder Status).
    /// Meldet, ob das Ergebnis angezeigt, abgeloest oder wegen eines Flush-Fehlers verworfen wurde.
    /// </summary>
    private async Task<ShowResult> ApplyLoadAsync(Guid? listId, int generation)
    {
        var (tasks, failed, stale) = await LoadStableAsync(listId, generation);
        if (generation != _generation)
        {
            return ShowResult.Superseded;
        }

        var flushed = await FlushNotesAsync();
        if (generation != _generation)
        {
            return ShowResult.Superseded;
        }

        if (!flushed)
        {
            return ShowResult.FlushFailed;
        }

        LoadFailed = failed;
        var selectedId = Selected?.Id;
        Items.Clear();
        foreach (var task in tasks)
        {
            Items.Add(Create(task, listId.GetValueOrDefault()));
        }

        Selected = Items.FirstOrDefault(item => item.Id == selectedId);

        _mutations.ReloadNeeded = _mutations.Pending > 0;
        if (failed)
        {
            AddCommand.NotifyCanExecuteChanged();
            return ShowResult.Shown;
        }

        Changed();
        if (stale && _mutations.Pending == 0)
        {
            _ = ApplyLoadAsync(listId, ++_generation);
        }

        return ShowResult.Shown;
    }

    /// <summary>
    /// Zeigt Aenderungen anderer Geraete in der angezeigten Liste; die Auswahl bleibt. Wird gerade umbenannt, geaendert oder
    /// eine Notiz getippt, wartet es: Eine laufende Aenderung laedt danach ohnehin neu, sonst die naechste Meldung.
    /// </summary>
    public async Task RefreshAsync()
    {
        if (_listId is not { } listId)
        {
            return;
        }

        if (_mutations.Pending > 0 || Items.Any(item => item.IsEditing) || OpenNotes().Any(note => note.HasUnsavedText))
        {
            _mutations.ReloadNeeded = true;
            return;
        }

        await ApplyLoadAsync(listId, ++_generation);
    }

    /// <summary>Speichert offene Notizen, bevor <see cref="Items"/> ersetzt wird; false bei einem Fehler, damit kein ungespeicherter Text verloren geht.</summary>
    private async Task<bool> FlushNotesAsync()
    {
        while (true)
        {
            var saved = true;
            foreach (var note in OpenNotes())
            {
                saved &= await note.FlushAsync();
            }

            if (!saved)
            {
                return false;
            }

            // Waehrend des Wartens koennen bereits gespeicherte Notizen erneut geaendert worden sein;
            // erst wenn nichts mehr offen ist, folgt ohne weiteres await das Leeren der Liste.
            if (!OpenNotes().Any(note => note.HasUnsavedText))
            {
                return true;
            }
        }
    }

    private List<NoteViewModel> OpenNotes() =>
        Items.Select(item => item.Note).OfType<NoteViewModel>().ToList();

    private async Task<(IReadOnlyList<TaskDto> Tasks, bool Failed, bool Stale)> LoadStableAsync(Guid? listId, int generation)
    {
        for (var attempt = 0; ; attempt++)
        {
            var version = _mutations.Version;
            var (tasks, failed) = await LoadAsync(listId);
            var changed = version != _mutations.Version;
            if (generation != _generation || !changed || attempt >= _maxLoadAttempts)
            {
                return (tasks, failed, changed);
            }
        }
    }

    private void OnMutation(bool started, Guid listId)
    {
        if (started)
        {
            _mutations.Started();
            return;
        }

        _mutations.Finished();
        Mutated?.Invoke();
        if (_mutations.Pending == 0 && _mutations.ReloadNeeded && _listId == listId)
        {
            _mutations.ReloadNeeded = false;
            _ = ApplyLoadAsync(listId, ++_generation);
        }
        else if (_mutations.Pending == 0 && _listId == listId)
        {
            _ = ResortAsync();
        }
    }

    [RelayCommand(CanExecute = nameof(CanAdd), AllowConcurrentExecutions = false)]
    private async Task AddAsync()
    {
        if (_listId is not { } listId || _adding)
        {
            return;
        }

        _adding = true;
        try
        {
            await AddCoreAsync(listId);
        }
        finally
        {
            _adding = false;
        }
    }

    private async Task AddCoreAsync(Guid listId)
    {
        var title = NewTitle;
        var recognition = Hint.Current;
        AddFailed = false;
        OnMutation(true, listId);
        var task = await TryAddAsync(listId, title, recognition);
        OnMutation(false, listId);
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
        await ResortAsync();
    }

    /// <summary>Waehlt die Aufgabe; meldet false, wenn sie nicht (mehr) in der Liste ist.</summary>
    public bool SelectTask(Guid id)
    {
        Selected = Items.FirstOrDefault(item => item.Id == id);
        return Selected is not null;
    }

    [RelayCommand]
    private void Select(TaskItemViewModel item) => Selected = item;

    /// <summary>Beim Verlassen der Details wird ein Notizentwurf gespeichert; scheitert das, oeffnen sich die Details wieder.</summary>
    partial void OnSelectedChanged(TaskItemViewModel? oldValue, TaskItemViewModel? newValue)
    {
        if (oldValue is not null)
        {
            oldValue.IsSelected = false;
            _ = FlushOnLeaveAsync(oldValue);
        }

        if (newValue is not null)
        {
            newValue.IsSelected = true;
            _ = newValue.OpenDetailsAsync();
        }
    }

    /// <summary>
    /// Scheitert das Speichern, zeigt die Auswahl wieder die Aufgabe; die Notiz meldet den Fehler und behaelt den Entwurf.
    /// </summary>
    private async Task FlushOnLeaveAsync(TaskItemViewModel left)
    {
        if (left.Note is not { } note || await note.FlushAsync())
        {
            return;
        }

        // Ein Neuladen waehrend des Speicherns hat Items ersetzt: die aktuelle Instanz waehlen, nicht die veraltete.
        // Nur wiederherstellen, wenn der Nutzer inzwischen nichts anderes gewaehlt hat.
        if (Selected is null && Items.FirstOrDefault(item => item.Id == left.Id) is { } current)
        {
            Selected = current;
        }
    }

    partial void OnNewTitleChanged(string value) => Hint.Update(value);

    private async Task<TaskDto?> TryAddAsync(Guid listId, string title, DateRecognition? recognition)
    {
        try
        {
            return await _creator.CreateAsync(listId, title, recognition);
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

    private TaskItemViewModel Create(TaskDto task, Guid listId)
    {
        void Mutation(bool started) => OnMutation(started, listId);
        var item = new TaskItemViewModel(
            task,
            service,
            row => RemoveAsync(row, listId),
            Mutation,
            (row, target) => MovedAsync(row, listId, target));
        void NoteChanged(bool hasNote)
        {
            item.HasNote = hasNote;
            Mutated?.Invoke();
        }

        if (notes is not null)
        {
            item.AttachNote(new NoteViewModel(task.Id, notes, NoteChanged, NoteVersions));
        }

        var reminder = reminders is null ? null : new ReminderViewModel(task.Id, reminders, task.DueDate is not null, clock);
        item.AttachSchedule(new ScheduleViewModel(new DueViewModel(task, service, Mutation, clock), reminder));
        return item;
    }

    /// <summary>Ersetzt die Ziele fuer "Verschieben nach ..." (alle Listen samt Eingang).</summary>
    public void SetTargets(IEnumerable<MoveTarget> targets)
    {
        Targets.Clear();
        foreach (var target in targets)
        {
            Targets.Add(target);
        }
    }

    /// <summary>Verschiebt eine angezeigte Aufgabe (z. B. per Ziehen auf eine Liste); unbekannte Aufgaben werden ignoriert.</summary>
    public async Task MoveTaskAsync(Guid taskId, Guid targetListId)
    {
        if (Items.FirstOrDefault(item => item.Id == taskId) is { } item)
        {
            await item.MoveToAsync(targetListId);
        }
    }

    private async Task MovedAsync(TaskItemViewModel item, Guid listId, Guid targetListId)
    {
        if (targetListId == listId)
        {
            item.SelectedTarget = null;
            return;
        }

        await RemoveAsync(item, listId);
        if (_listId == targetListId)
        {
            await ApplyLoadAsync(targetListId, ++_generation);
            return;
        }

        await ReportCountAsync(targetListId);
    }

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
            if (Selected == shown)
            {
                Selected = null;
            }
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
