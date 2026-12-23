using System.Globalization;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Huskety.App.Application.Tasks;
using Huskety.App.Resources;

namespace Huskety.App.ViewModels.Tasks;

/// <summary>Eine Aufgabenzeile: abhaken (und wieder zuruecknehmen), umbenennen, loeschen.</summary>
public sealed partial class TaskItemViewModel : ObservableObject
{
    private readonly ITaskService _service;
    private readonly Func<TaskItemViewModel, Task> _removed;
    private readonly Func<TaskItemViewModel, Guid, Task> _moved;
    private readonly Action<bool> _mutation;
    private bool _savedCompleted;
    private bool _isMoving;

    /// <summary>Zielliste der Auswahl "Verschieben nach ..."; nach dem Verschieben wieder leer.</summary>
    [ObservableProperty]
    private MoveTarget? _selectedTarget;

    [ObservableProperty]
    private string _title;

    [ObservableProperty]
    private bool _isCompleted;

    /// <summary>Wahr, solange die Details dieser Aufgabe angezeigt werden.</summary>
    [ObservableProperty]
    private bool _isSelected;

    [ObservableProperty]
    private bool _isEditing;

    /// <summary>Wahr, wenn die Aufgabe eine nicht leere Notiz hat; die Zeile zeigt dann ein Notiz-Symbol.</summary>
    [ObservableProperty]
    private bool _hasNote;

    /// <summary>Wahr, wenn die letzte Aenderung (Haekchen, Umbenennen, Loeschen) nicht gespeichert werden konnte.</summary>
    [ObservableProperty]
    private bool _saveFailed;

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(CommitRenameCommand))]
    private string _editTitle;

    public TaskItemViewModel(
        TaskDto task,
        ITaskService service,
        Func<TaskItemViewModel, Task> removed,
        Action<bool>? mutation = null,
        Func<TaskItemViewModel, Guid, Task>? moved = null)
    {
        _service = service;
        _removed = removed;
        _moved = moved ?? ((item, _) => removed(item));
        _mutation = mutation ?? (_ => { });
        Id = task.Id;
        _title = task.Title;
        _editTitle = task.Title;
        _isCompleted = task.Completed;
        _savedCompleted = task.Completed;
        _hasNote = task.HasNote;
        CreatedText = task.CreatedOn is { } day
            ? Strings.Format(nameof(Strings.CreatedOn), day.ToString(Strings.DayMonthFormat, CultureInfo.CurrentCulture))
            : string.Empty;
    }

    public Guid Id { get; }

    /// <summary>Z. B. "Erstellt am 12. Dezember".</summary>
    public string CreatedText { get; }

    /// <summary>Das aufklappbare Notizfeld; null, wenn die Zeile ohne Notizdienst erzeugt wurde.</summary>
    public NoteViewModel? Note { get; private set; }

    public void AttachNote(NoteViewModel note) => Note = note;

    /// <summary>Faelligkeit und Erinnerung; null, wenn die Zeile ohne diese Dienste erzeugt wurde.</summary>
    public ScheduleViewModel? Schedule { get; private set; }

    public void AttachSchedule(ScheduleViewModel schedule) => Schedule = schedule;

    /// <summary>Laedt Notiz und Erinnerung, sobald die Details gezeigt werden. Fehler melden beide selbst.</summary>
    public Task OpenDetailsAsync() =>
        Task.WhenAll(Note?.OpenAsync() ?? Task.CompletedTask, Schedule?.OpenAsync() ?? Task.CompletedTask);

    /// <summary>
    /// Wird vom Kontrollkaestchen nach dem Umschalten ausgeloest; <see cref="IsCompleted"/> ist dann schon aktuell.
    /// Klicks waehrend des Speicherns werden nachgezogen, bei einem Fehler springt das Haekchen auf den gespeicherten Stand zurueck.
    /// </summary>
    [RelayCommand]
    private async Task ToggleAsync()
    {
        SaveFailed = false;
        _mutation(true);
        try
        {
            while (_savedCompleted != IsCompleted)
            {
                var target = IsCompleted;
                await _service.SetCompletedAsync(Id, target, CancellationToken.None);
                _savedCompleted = target;
            }
        }
        catch (Exception)
        {
            IsCompleted = _savedCompleted;
            SaveFailed = true;
        }
        finally
        {
            _mutation(false);
        }
    }

    [RelayCommand]
    private void BeginRename()
    {
        EditTitle = Title;
        IsEditing = true;
    }

    [RelayCommand(CanExecute = nameof(CanCommitRename))]
    private async Task CommitRenameAsync()
    {
        var title = EditTitle;
        SaveFailed = false;
        _mutation(true);
        try
        {
            await _service.RenameAsync(Id, title, CancellationToken.None);
        }
        catch (Exception)
        {
            SaveFailed = true;
            return;
        }
        finally
        {
            _mutation(false);
        }

        Title = title.Trim();
        IsEditing = false;
    }

    [RelayCommand]
    private void CancelRename() => IsEditing = false;

    [RelayCommand]
    private async Task DeleteAsync()
    {
        SaveFailed = false;
        SetNoteLocked(true);
        _mutation(true);
        try
        {
            await _service.DeleteAsync(Id, CancellationToken.None);
        }
        catch (Exception)
        {
            SaveFailed = true;
            SetNoteLocked(false);
            return;
        }
        finally
        {
            _mutation(false);
        }

        await _removed(this);
    }

    partial void OnSelectedTargetChanged(MoveTarget? value)
    {
        if (value is not null)
        {
            _ = MoveToAsync(value.Id);
        }
    }

    /// <summary>Haengt die Aufgabe ans Ende der Zielliste. Bei einem Fehler bleibt sie, wo sie ist.</summary>
    public async Task MoveToAsync(Guid targetListId)
    {
        if (_isMoving)
        {
            SelectedTarget = null;
            return;
        }

        _isMoving = true;
        SetNoteLocked(true);
        try
        {
            await MoveCoreAsync(targetListId);
        }
        finally
        {
            SetNoteLocked(false);
            _isMoving = false;
        }
    }

    /// <summary>Sperrt das Notizfeld waehrend einer Mutation, damit kein Text zwischen Speichern und Entfernen der Zeile verloren geht.</summary>
    private void SetNoteLocked(bool locked)
    {
        if (Note is { } note)
        {
            note.IsLocked = locked;
        }
    }

    private async Task MoveCoreAsync(Guid targetListId)
    {
        SaveFailed = false;
        _mutation(true);
        try
        {
            if (!await SaveNoteAndMoveAsync(targetListId))
            {
                SelectedTarget = null;
                SaveFailed = true;
                return;
            }
        }
        finally
        {
            _mutation(false);
        }

        try
        {
            await _moved(this, targetListId);
        }
        catch (Exception)
        {
            SelectedTarget = null;
            SaveFailed = true;
        }
    }

    private async Task<bool> SaveNoteAndMoveAsync(Guid targetListId)
    {
        try
        {
            if (Note is { } note && !await note.FlushAsync())
            {
                return false;
            }

            await _service.MoveAsync(Id, targetListId, CancellationToken.None);
            return true;
        }
        catch (Exception)
        {
            return false;
        }
    }

    private bool CanCommitRename() => !string.IsNullOrWhiteSpace(EditTitle);
}
