using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Huskety.App.Application.Tasks;
using Huskety.App.Application.Today;
using Huskety.App.Resources;

namespace Huskety.App.ViewModels.Today;

/// <summary>
/// Die Ansicht "Heute": heute faellige und ueberfaellige Aufgaben aus allen Listen als flache Liste.
/// Sie laedt sich um Mitternacht und beim Zurueckkehren der App in den Vordergrund neu.
/// </summary>
public sealed partial class TodayViewModel : ObservableObject, IDisposable
{
    private readonly ITodayService _service;
    private readonly ITaskService _tasks;
    private readonly MidnightTimer _midnight;
    private readonly SynchronizationContext? _context = SynchronizationContext.Current;
    private int _generation;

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
        _midnight = new MidnightTimer(time, () => Post(Refresh));
    }

    public string Title { get; } = Strings.TodayTitle;

    public ObservableCollection<TodayItemViewModel> Items { get; } = [];

    public int Count => Items.Count;

    public bool IsEmpty => Items.Count == 0 && !LoadFailed;

    /// <summary>Wird ausgeloest, wenn der Nutzer die Ansicht waehlt.</summary>
    public event Action? SelectRequested;

    /// <summary>Laedt neu und plant die naechste Mitternacht; auch nach der Rueckkehr in den Vordergrund aufrufen.</summary>
    public void Refresh()
    {
        _midnight.Restart();
        _ = ReloadAsync();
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
        Items.Clear();
        foreach (var task in tasks)
        {
            Items.Add(new TodayItemViewModel(task, _tasks, CompletedAsync));
        }

        Changed();
    }

    public void Dispose() => _midnight.Dispose();

    [RelayCommand]
    private void Select() => SelectRequested?.Invoke();

    private async Task CompletedAsync(TodayItemViewModel item)
    {
        Items.Remove(item);
        Changed();
        await ReloadAsync();
    }

    private void Changed()
    {
        OnPropertyChanged(nameof(Count));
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
