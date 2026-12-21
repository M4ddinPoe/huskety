using System.Globalization;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Huskety.App.Application.Tasks;

namespace Huskety.App.ViewModels.Tasks;

/// <summary>
/// Die Faelligkeit einer Aufgabe: Tag und freiwillige Uhrzeit (Wanduhrzeit ohne Zeitzone).
/// Jede Aenderung wird sofort lokal gespeichert; bei einem Fehler springt die Anzeige auf den gespeicherten Stand zurueck.
/// </summary>
public sealed partial class DueViewModel : ObservableObject
{
    private readonly Guid _taskId;
    private readonly ITaskService _service;
    private readonly Action<bool> _mutation;
    private DateOnly? _savedDate;
    private TimeOnly? _savedTime;
    private bool _syncing;
    private bool _saving;
    private bool _dirty;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasDate), nameof(SummaryText))]
    private DateTimeOffset? _date;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(SummaryText))]
    private TimeSpan? _time;

    /// <summary>Wahr, wenn die Aufgabe offen und ihre Faelligkeit erreicht ist; die Oberflaeche zeigt dann Symbol und Text.</summary>
    [ObservableProperty]
    private bool _isOverdue;

    [ObservableProperty]
    private bool _failed;

    public DueViewModel(TaskDto task, ITaskService service, Action<bool>? mutation = null)
    {
        _taskId = task.Id;
        _service = service;
        _mutation = mutation ?? (_ => { });
        _savedDate = task.DueDate;
        _savedTime = task.DueTime;
        _date = ToPicker(task.DueDate);
        _time = task.DueTime?.ToTimeSpan();
        _isOverdue = task.IsOverdue;
    }

    public bool HasDate => Date is not null;

    /// <summary>Faelligkeit als Text, z. B. "14.03.2026 09:00"; leer ohne Faelligkeit.</summary>
    public string SummaryText => Format(ToDate(Date), ToTime(Time));

    /// <summary>Wird bei einem Wechsel zwischen "mit" und "ohne Faelligkeitstag" aufgerufen.</summary>
    public event Action<bool>? HasDateChanged;

    [RelayCommand]
    private void Clear() => Date = null;

    partial void OnDateChanged(DateTimeOffset? value)
    {
        if (_syncing)
        {
            return;
        }

        if (value is null)
        {
            Sync(() => Time = null);
        }

        HasDateChanged?.Invoke(value is not null);
        _ = SaveAsync();
    }

    partial void OnTimeChanged(TimeSpan? value)
    {
        if (!_syncing)
        {
            _ = SaveAsync();
        }
    }

    private async Task SaveAsync()
    {
        if (_saving)
        {
            _dirty = true;
            return;
        }

        _saving = true;
        Failed = false;
        _mutation(true);
        try
        {
            do
            {
                _dirty = false;
                await SaveOnceAsync();
            }
            while (_dirty && !Failed);
        }
        finally
        {
            _saving = false;
            _mutation(false);
        }
    }

    private async Task SaveOnceAsync()
    {
        try
        {
            var due = await _service.SetDueAsync(_taskId, ToDate(Date), ToTime(Time), CancellationToken.None);
            (_savedDate, _savedTime) = (due.Date, due.Time);
            IsOverdue = due.IsOverdue;
        }
        catch (Exception)
        {
            Failed = true;
            Sync(() => (Date, Time) = (ToPicker(_savedDate), _savedTime?.ToTimeSpan()));
            HasDateChanged?.Invoke(_savedDate is not null);
        }
    }

    private void Sync(Action change)
    {
        _syncing = true;
        try
        {
            change();
        }
        finally
        {
            _syncing = false;
        }
    }

    private static string Format(DateOnly? date, TimeOnly? time)
    {
        if (date is not { } day)
        {
            return string.Empty;
        }

        var text = day.ToString("d", CultureInfo.CurrentCulture);
        return time is { } clock ? $"{text} {clock.ToString("t", CultureInfo.CurrentCulture)}" : text;
    }

    /// <summary>Der Tag der Auswahl als Wanduhrzeit: der Versatz des Auswahlfelds spielt keine Rolle.</summary>
    private static DateOnly? ToDate(DateTimeOffset? picked) => picked is { } value ? DateOnly.FromDateTime(value.DateTime) : null;

    private static TimeOnly? ToTime(TimeSpan? picked) => picked is { } value ? TimeOnly.FromTimeSpan(value) : null;

    private static DateTimeOffset? ToPicker(DateOnly? date) =>
        date is { } day ? new DateTimeOffset(day.ToDateTime(TimeOnly.MinValue), TimeSpan.Zero) : null;
}
