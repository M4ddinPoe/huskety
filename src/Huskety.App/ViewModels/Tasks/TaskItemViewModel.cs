using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Huskety.App.Application.Tasks;

namespace Huskety.App.ViewModels.Tasks;

/// <summary>Eine Aufgabenzeile: abhaken (und wieder zuruecknehmen), umbenennen, loeschen.</summary>
public sealed partial class TaskItemViewModel : ObservableObject
{
    private readonly ITaskService _service;
    private readonly Func<TaskItemViewModel, Task> _removed;
    private bool _savedCompleted;

    [ObservableProperty]
    private string _title;

    [ObservableProperty]
    private bool _isCompleted;

    [ObservableProperty]
    private bool _isEditing;

    /// <summary>Wahr, wenn die letzte Aenderung (Haekchen, Umbenennen, Loeschen) nicht gespeichert werden konnte.</summary>
    [ObservableProperty]
    private bool _saveFailed;

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(CommitRenameCommand))]
    private string _editTitle;

    public TaskItemViewModel(TaskDto task, ITaskService service, Func<TaskItemViewModel, Task> removed)
    {
        _service = service;
        _removed = removed;
        Id = task.Id;
        _title = task.Title;
        _editTitle = task.Title;
        _isCompleted = task.Completed;
        _savedCompleted = task.Completed;
    }

    public Guid Id { get; }

    /// <summary>
    /// Wird vom Kontrollkaestchen nach dem Umschalten ausgeloest; <see cref="IsCompleted"/> ist dann schon aktuell.
    /// Klicks waehrend des Speicherns werden nachgezogen, bei einem Fehler springt das Haekchen auf den gespeicherten Stand zurueck.
    /// </summary>
    [RelayCommand]
    private async Task ToggleAsync()
    {
        SaveFailed = false;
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
        try
        {
            await _service.RenameAsync(Id, title, CancellationToken.None);
        }
        catch (Exception)
        {
            SaveFailed = true;
            return;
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
        try
        {
            await _service.DeleteAsync(Id, CancellationToken.None);
        }
        catch (Exception)
        {
            SaveFailed = true;
            return;
        }

        await _removed(this);
    }

    private bool CanCommitRename() => !string.IsNullOrWhiteSpace(EditTitle);
}
