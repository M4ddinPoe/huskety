using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Huskety.App.Application.Notes;

namespace Huskety.App.ViewModels.Tasks;

/// <summary>
/// Das aufklappbare Notizfeld einer Aufgabe (Markdown). Der Text wird beim ersten Aufklappen geladen und
/// beim Wechsel in die Vorschau, beim Zuklappen und mit dem Speichern-Knopf lokal gespeichert.
/// </summary>
public sealed partial class NoteViewModel : ObservableObject
{
    private readonly Guid _taskId;
    private readonly INoteService _service;
    private readonly Action<bool> _hasNoteChanged;
    private string _savedText = string.Empty;
    private bool _loaded;

    [ObservableProperty]
    private bool _isOpen;

    /// <summary>Wahr zeigt die gerenderte Vorschau, falsch das Eingabefeld mit dem Rohtext.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsEditing))]
    private bool _isPreview;

    [ObservableProperty]
    private string _text = string.Empty;

    [ObservableProperty]
    private bool _failed;

    public NoteViewModel(Guid taskId, INoteService service, Action<bool> hasNoteChanged)
    {
        _taskId = taskId;
        _service = service;
        _hasNoteChanged = hasNoteChanged;
    }

    public int MaxLength { get; } = INoteService.MaxLength;

    public bool IsEditing => !IsPreview;

    [RelayCommand]
    private async Task ToggleOpenAsync()
    {
        if (IsOpen)
        {
            if (await SaveCoreAsync())
            {
                IsOpen = false;
            }

            return;
        }

        if (await LoadAsync())
        {
            IsPreview = !string.IsNullOrWhiteSpace(Text);
            IsOpen = true;
        }
    }

    [RelayCommand]
    private async Task TogglePreviewAsync()
    {
        if (!IsPreview && !await SaveCoreAsync())
        {
            return;
        }

        IsPreview = !IsPreview;
    }

    [RelayCommand]
    private async Task SaveAsync() => await SaveCoreAsync();

    private async Task<bool> LoadAsync()
    {
        if (_loaded)
        {
            return true;
        }

        Failed = false;
        try
        {
            _savedText = await _service.GetAsync(_taskId, CancellationToken.None);
        }
        catch (Exception)
        {
            Failed = true;
            return false;
        }

        Text = _savedText;
        _loaded = true;
        return true;
    }

    private async Task<bool> SaveCoreAsync()
    {
        if (Text == _savedText)
        {
            return true;
        }

        Failed = false;
        var text = Text;
        try
        {
            var hasNote = await _service.SaveAsync(_taskId, text, CancellationToken.None);
            _savedText = text;
            _hasNoteChanged(hasNote);
            return true;
        }
        catch (Exception)
        {
            Failed = true;
            return false;
        }
    }
}
