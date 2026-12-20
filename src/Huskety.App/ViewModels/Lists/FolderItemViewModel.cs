using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Huskety.App.Application.Lists;
using Lucide.Avalonia;

namespace Huskety.App.ViewModels.Lists;

/// <summary>Ein Ordner der Listenuebersicht: auf-/zuklappen, umbenennen, loeschen. Seine Listen bleiben beim Loeschen erhalten.</summary>
public sealed partial class FolderItemViewModel : ObservableObject
{
    private readonly IFolderService _service;
    private readonly Func<Guid?, Task> _reload;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsExpanded))]
    [NotifyPropertyChangedFor(nameof(ToggleIcon))]
    private bool _isCollapsed;

    [ObservableProperty]
    private bool _isEditing;

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(CommitRenameCommand))]
    private string _editName;

    public FolderItemViewModel(FolderDto folder, IFolderService service, Func<Guid?, Task> reload)
    {
        _service = service;
        _reload = reload;
        Id = folder.Id;
        Name = folder.Name;
        _editName = folder.Name;
        _isCollapsed = folder.IsCollapsed;
    }

    public Guid Id { get; }

    public string Name { get; }

    public ObservableCollection<ListItemViewModel> Lists { get; } = [];

    public bool IsExpanded => !IsCollapsed;

    public LucideIconKind ToggleIcon => IsCollapsed ? LucideIconKind.ChevronRight : LucideIconKind.ChevronDown;

    [RelayCommand]
    private async Task ToggleAsync()
    {
        await _service.SetCollapsedAsync(Id, !IsCollapsed, CancellationToken.None);
        IsCollapsed = !IsCollapsed;
    }

    [RelayCommand]
    private void BeginRename()
    {
        EditName = Name;
        IsEditing = true;
    }

    [RelayCommand(CanExecute = nameof(CanCommitRename))]
    private async Task CommitRenameAsync()
    {
        await _service.RenameAsync(Id, EditName, CancellationToken.None);
        await _reload(null);
    }

    [RelayCommand]
    private void CancelRename() => IsEditing = false;

    [RelayCommand]
    private async Task DeleteAsync()
    {
        await _service.DeleteAsync(Id, CancellationToken.None);
        await _reload(null);
    }

    private bool CanCommitRename() => !string.IsNullOrWhiteSpace(EditName);
}
