using System.Collections.ObjectModel;
using System.Globalization;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Huskety.App.Application.Tasks;
using Huskety.App.Application.Today;
using Huskety.App.Resources;

namespace Huskety.App.ViewModels.Today;

/// <summary>
/// Die Ansicht "Heute": heute faellige und ueberfaellige Aufgaben aus allen Listen, nach Listen gruppiert.
/// Sie laedt sich um Mitternacht und beim Zurueckkehren der App in den Vordergrund neu.
/// </summary>
public sealed partial class TodayViewModel : ObservableObject, IDisposable
{
    private readonly ITodayService _service;
    private readonly ITaskService _tasks;
    private readonly TimeProvider _time;
    private readonly MidnightTimer _midnight;
    private readonly SynchronizationContext? _context = SynchronizationContext.Current;
    private int _generation;
    private int _reloadQueued;
    private Guid? _openId;

    [ObservableProperty]
    private bool _isSelected;

    /// <summary>Wahr, wenn das Laden scheiterte; die View zeigt dann einen Fehler statt des Leerzustands.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsEmpty))]
    private bool _loadFailed;

    public TodayViewModel(ITodayService service, ITaskService tasks, TimeProvider time)
    {
        _service = service;
        _tasks = tasks;
        _time = time;
        _midnight = new MidnightTimer(time, () => Post(Refresh));
    }

    public string Title { get; } = Strings.TodayTitle;

    public ObservableCollection<TodayItemViewModel> Items { get; } = [];

    /// <summary>Dieselben Aufgaben nach Listen gruppiert; die Gruppe mit der dringendsten Aufgabe steht oben.</summary>
    public ObservableCollection<TodayGroupViewModel> Groups { get; } = [];

    public int Count => Items.Count;

    /// <summary>Der heutige Tag, z. B. "Samstag, 19. Dezember".</summary>
    public string DateText
    {
        get
        {
            var now = _time.GetLocalNow();
            return $"{now.ToString("dddd", CultureInfo.CurrentCulture)}, {now.ToString("m", CultureInfo.CurrentCulture)}";
        }
    }

    /// <summary>Z. B. "5 Aufgaben · Samstag, 19. Dezember".</summary>
    public string Subtitle =>
        $"{(Count == 1 ? Strings.TaskCountOne : Strings.Format(nameof(Strings.TaskCountMany), Count))} · {DateText}";

    public bool IsEmpty => Items.Count == 0 && !LoadFailed;

    /// <summary>Wird ausgeloest, wenn der Nutzer die Ansicht waehlt.</summary>
    public event Action? SelectRequested;

    /// <summary>Wird ausgeloest, wenn der Nutzer die Details einer Aufgabe oeffnet.</summary>
    public event Action<TodayItemViewModel>? OpenRequested;

    /// <summary>Wird ausgeloest, nachdem eine Aufgabe hier abgehakt wurde.</summary>
    public event Action<Guid>? Completed;

    /// <summary>Laedt neu und plant die naechste Mitternacht; auch nach der Rueckkehr in den Vordergrund aufrufen.</summary>
    public void Refresh()
    {
        _midnight.Restart();
        _ = ReloadAsync();
    }

    /// <summary>Fasst mehrere Anforderungen in kurzer Folge (z. B. Aenderung und Zaehler) zu einem Neuladen zusammen.</summary>
    public async Task RequestReloadAsync()
    {
        if (Interlocked.CompareExchange(ref _reloadQueued, 1, 0) != 0)
        {
            return;
        }

        try
        {
            await Task.Yield();
            await ReloadAsync();
        }
        finally
        {
            Interlocked.Exchange(ref _reloadQueued, 0);
        }
    }

    public async Task ReloadAsync()
    {
        var generation = ++_generation;
        IReadOnlyList<TodayTaskDto> tasks;
        var failed = false;
        try
        {
            tasks = await _service.GetTodayAsync(CancellationToken.None);
        }
        catch (Exception)
        {
            tasks = [];
            failed = true;
        }

        if (generation != _generation)
        {
            return;
        }

        LoadFailed = failed;
        Rebuild(tasks);
        Changed();
    }

    public void Dispose() => _midnight.Dispose();

    /// <summary>Hebt die Aufgabe hervor, deren Details offen sind; die Markierung uebersteht das Neuladen.</summary>
    public void MarkOpen(Guid? taskId)
    {
        _openId = taskId;
        foreach (var item in Items)
        {
            item.IsSelected = item.Id == taskId;
        }
    }

    [RelayCommand]
    private void Select() => SelectRequested?.Invoke();

    [RelayCommand]
    private void Open(TodayItemViewModel item) => OpenRequested?.Invoke(item);

    private void Rebuild(IReadOnlyList<TodayTaskDto> tasks)
    {
        Items.Clear();
        Groups.Clear();
        foreach (var group in tasks.GroupBy(task => task.ListId))
        {
            Groups.Add(new TodayGroupViewModel(
                group.First(), group.Select(task => new TodayItemViewModel(task, _tasks, CompletedAsync, _time)).ToList()));
        }

        var byId = Groups.SelectMany(group => group.Items).ToDictionary(item => item.Id);
        foreach (var task in tasks)
        {
            Items.Add(byId[task.Id]);
        }

        MarkOpen(_openId);
    }

    private async Task CompletedAsync(TodayItemViewModel item)
    {
        Completed?.Invoke(item.Id);
        Items.Remove(item);
        RemoveFromGroups(item);
        Changed();
        await ReloadAsync();
    }

    private void RemoveFromGroups(TodayItemViewModel item)
    {
        var group = Groups.FirstOrDefault(candidate => candidate.Items.Contains(item));
        if (group is null)
        {
            return;
        }

        group.Items.Remove(item);
        if (group.Items.Count == 0)
        {
            Groups.Remove(group);
        }
    }

    private void Changed()
    {
        OnPropertyChanged(nameof(Count));
        OnPropertyChanged(nameof(DateText));
        OnPropertyChanged(nameof(Subtitle));
        OnPropertyChanged(nameof(IsEmpty));
    }

    /// <summary>Der Zeitgeber laeuft auf einem anderen Thread; die Oberflaeche darf nur auf ihrem eigenen geaendert werden.</summary>
    private void Post(Action action)
    {
        if (_context is null)
        {
            action();
            return;
        }

        _context.Post(_ => action(), null);
    }
}
