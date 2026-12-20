using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Huskety.App.Application.Tasks;

namespace Huskety.App.ViewModels.Tasks;

/// <summary>Eine Aufgabenzeile: abhaken (und wieder zuruecknehmen), umbenennen, loeschen.</summary>
public sealed partial class TaskItemViewModel : ObservableObject
{
    private readonly ITaskService _service;
    private readonly Action<TaskItemViewModel> _removed;

    [ObservableProperty]
    private string _title;

    [ObservableProperty]
    private bool _isCompleted;

    [ObservableProperty]
    private bool _isEditing;

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(CommitRenameCommand))]
    private string _editTitle;

    public TaskItemViewModel(TaskDto task, ITaskService service, Action<TaskItemViewModel> removed)
    {
        _service = service;
        _removed = removed;
        Id = task.Id;
        _title = task.Title;
        _editTitle = task.Title;
        _isCompleted = task.Completed;
    }

    public Guid Id { get; }

    /// <summary>Wird vom Kontrollkaestchen nach dem Umschalten ausgeloest; <see cref="IsCompleted"/> ist dann schon aktuell.</summary>
    [RelayCommand]
    private Task ToggleAsync() => _service.SetCompletedAsync(Id, IsCompleted, CancellationToken.None);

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
        await _service.RenameAsync(Id, title, CancellationToken.None);
        Title = title.Trim();
        IsEditing = false;
    }

    [RelayCommand]
    private void CancelRename() => IsEditing = false;

    [RelayCommand]
    private async Task DeleteAsync()
    {
        await _service.DeleteAsync(Id, CancellationToken.None);
        _removed(this);
    }

    private bool CanCommitRename() => !string.IsNullOrWhiteSpace(EditTitle);
}
