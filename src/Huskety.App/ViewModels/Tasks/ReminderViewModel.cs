using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Huskety.App.Application.Reminders;
using Huskety.App.Resources;

namespace Huskety.App.ViewModels.Tasks;

/// <summary>
/// Die (hoechstens eine) Erinnerung einer Aufgabe: ein fester Tag mit Uhrzeit. Die Schnellwahl "vor der Faelligkeit"
/// wird beim Speichern in einen festen Zeitpunkt umgerechnet und danach als solcher angezeigt.
/// Jede vollstaendige Aenderung wird sofort lokal gespeichert.
/// </summary>
public sealed partial class ReminderViewModel : ObservableObject
{
    private static readonly int[] _presetMinutes = [0, 5, 15, 60, 1440];

    private readonly Guid _taskId;
    private readonly IReminderService _service;
    private readonly TimeProvider _clock;
    private readonly OffsetChoice _none = new(null, Strings.ReminderNone);
    private ReminderDto? _saved;
    private bool _loaded;
    private bool _syncing;
    private bool _saving;
    private bool _dirty;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(SummaryText))]
    private OffsetChoice _selectedOffset;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(SummaryText))]
    private DateTimeOffset? _remindDate;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(SummaryText))]
    private TimeSpan? _remindTime;

    /// <summary>Wahr, wenn die Aufgabe einen Faelligkeitstag hat; nur dann gibt es "vor der Faelligkeit".</summary>
    [ObservableProperty]
    private bool _hasDueDate;

    [ObservableProperty]
    private bool _failed;

    [ObservableProperty]
    private bool _loadFailed;

    public ReminderViewModel(Guid taskId, IReminderService service, bool hasDueDate, TimeProvider? clock = null)
    {
        _taskId = taskId;
        _service = service;
        _hasDueDate = hasDueDate;
        _clock = clock ?? TimeProvider.System;
        Offsets = [_none, .. _presetMinutes.Select(Choice)];
        _selectedOffset = _none;
    }

    public ObservableCollection<OffsetChoice> Offsets { get; }

    /// <summary>Die Erinnerung als Text fuer die Details; ohne vollstaendige Erinnerung "Nicht gesetzt".</summary>
    public string SummaryText
    {
        get
        {
            // Das Auswahlfeld meldet beim Austausch seiner Eintraege kurz null.
            if (SelectedOffset is { Minutes: not null } offset)
            {
                return offset.Name;
            }

            return RemindDate is { } date && RemindTime is { } time
                ? DueTexts.Summary(DateOnly.FromDateTime(date.DateTime), TimeOnly.FromTimeSpan(time), DueTexts.Today(_clock))
                : Strings.NotSet;
        }
    }

    /// <summary>Laedt die gespeicherte Erinnerung beim ersten Aufklappen; bei einem Fehler wird beim naechsten Mal erneut versucht.</summary>
    public async Task LoadAsync()
    {
        if (_loaded)
        {
            return;
        }

        LoadFailed = false;
        try
        {
            _saved = await _service.GetAsync(_taskId, CancellationToken.None);
        }
        catch (Exception)
        {
            LoadFailed = true;
            return;
        }

        Apply(_saved);
        _loaded = true;
    }

    /// <summary>Ohne Faelligkeitstag entfernt der Dienst die Erinnerung vor der Faelligkeit; die Anzeige folgt dem.</summary>
    partial void OnHasDueDateChanged(bool value)
    {
        if (value || !_loaded || SelectedOffset.Minutes is null)
        {
            return;
        }

        _saved = null;
        _loaded = false;
        Sync(() => SelectedOffset = _none);
    }

    [RelayCommand]
    private void Clear()
    {
        Sync(() => (SelectedOffset, RemindDate, RemindTime) = (_none, null, null));
        _ = SaveAsync();
    }

    partial void OnSelectedOffsetChanged(OffsetChoice value)
    {
        if (_syncing)
        {
            return;
        }

        if (value is null)
        {
            Sync(() => SelectedOffset = _none);
        }

        if (value?.Minutes is not null)
        {
            Sync(() => (RemindDate, RemindTime) = (null, null));
        }

        _ = SaveAsync();
    }

    partial void OnRemindDateChanged(DateTimeOffset? value) => AbsoluteChanged();

    partial void OnRemindTimeChanged(TimeSpan? value) => AbsoluteChanged();

    private void AbsoluteChanged()
    {
        var partial = (RemindDate is null) != (RemindTime is null);
        if (_syncing || partial)
        {
            return;
        }

        if (RemindDate is not null)
        {
            Sync(() => SelectedOffset = _none);
        }

        _ = SaveAsync();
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
        }
    }

    private async Task SaveOnceAsync()
    {
        var current = Current();
        if (current is null && IsPartial())
        {
            return;
        }

        try
        {
            await _service.SetAsync(_taskId, current, CancellationToken.None);
            _saved = current;
            if (current?.MinutesBefore is { } minutes)
            {
                await ShowResolvedAsync(minutes);
            }
        }
        catch (Exception)
        {
            Failed = true;
            Apply(_saved);
        }
    }

    /// <summary>
    /// Nach einer Schnellwahl zeigt die Oberflaeche den vom Dienst ausgerechneten festen Zeitpunkt, solange der Nutzer
    /// inzwischen nichts anderes eingestellt hat.
    /// </summary>
    private async Task ShowResolvedAsync(int minutes)
    {
        var resolved = await _service.GetAsync(_taskId, CancellationToken.None);
        if (SelectedOffset.Minutes == minutes && RemindDate is null && RemindTime is null)
        {
            _saved = resolved;
            Apply(resolved);
        }
    }

    /// <summary>Ein Tag ohne Uhrzeit (oder umgekehrt) ist noch keine Erinnerung und wird nicht gespeichert.</summary>
    private bool IsPartial() => SelectedOffset.Minutes is null && (RemindDate is null) != (RemindTime is null);

    private ReminderDto? Current()
    {
        if (SelectedOffset.Minutes is { } minutes)
        {
            return ReminderDto.Before(minutes);
        }

        return RemindDate is { } date && RemindTime is { } time
            ? ReminderDto.At(DateOnly.FromDateTime(date.DateTime), TimeOnly.FromTimeSpan(time))
            : null;
    }

    private void Apply(ReminderDto? reminder) => Sync(() =>
    {
        SelectedOffset = reminder?.MinutesBefore is { } minutes ? Find(minutes) : _none;
        RemindDate = reminder?.Date is { } day ? new DateTimeOffset(day.ToDateTime(TimeOnly.MinValue), TimeSpan.Zero) : null;
        RemindTime = reminder?.Time?.ToTimeSpan();
    });

    private OffsetChoice Find(int minutes)
    {
        var found = Offsets.FirstOrDefault(choice => choice.Minutes == minutes);
        if (found is null)
        {
            found = Choice(minutes);
            Offsets.Add(found);
        }

        return found;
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

    private static OffsetChoice Choice(int minutes) => new(minutes, minutes switch
    {
        0 => Strings.ReminderAtDue,
        60 => Strings.ReminderHourBefore,
        1440 => Strings.ReminderDayBefore,
        _ => Strings.Format(nameof(Strings.ReminderMinutesBefore), minutes),
    });
}
