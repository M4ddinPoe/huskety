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
    private Task _saveChain = Task.CompletedTask;
    private string _savedText = string.Empty;
    private bool _loaded;
    private bool _toggling;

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

    /// <summary>Wahr, wenn das Laden scheiterte; der Fehler wird ausserhalb des (dann geschlossenen) Notizfelds angezeigt.</summary>
    [ObservableProperty]
    private bool _loadFailed;

    /// <summary>Wahr, solange die Aufgabe verschoben oder geloescht wird; das Eingabefeld ist dann schreibgeschuetzt.</summary>
    [ObservableProperty]
    private bool _isLocked;

    public NoteViewModel(Guid taskId, INoteService service, Action<bool> hasNoteChanged)
    {
        _taskId = taskId;
        _service = service;
        _hasNoteChanged = hasNoteChanged;
    }

    public int MaxLength { get; } = INoteService.MaxLength;

    public bool IsEditing => !IsPreview;

    /// <summary>Keine parallelen Ausfuehrungen: ein zweites Oeffnen waehrend des Ladens koennte einen Entwurf ueberschreiben.</summary>
    [RelayCommand(AllowConcurrentExecutions = false)]
    private async Task ToggleOpenAsync()
    {
        if (_toggling)
        {
            return;
        }

        _toggling = true;
        try
        {
            await ToggleOpenCoreAsync();
        }
        finally
        {
            _toggling = false;
        }
    }

    /// <summary>
    /// Laedt und oeffnet die Notiz fuer die Details; ist sie schon offen, bleibt der Entwurf unveraendert.
    /// Die Zahl der anderen Fassungen wird jedes Mal neu gelesen, eine offen gebliebene Ansicht "Fassungen" geschlossen.
    /// </summary>
    public async Task OpenAsync()
    {
        Versions?.CloseCommand.Execute(null);
        if (!IsOpen)
        {
            await ToggleOpenAsync();
        }

        await RefreshVersionCountAsync();
    }

    private async Task ToggleOpenCoreAsync()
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
        LoadFailed = false;
        try
        {
            _savedText = await _service.GetAsync(_taskId, CancellationToken.None);
        }
        catch (Exception)
        {
            Failed = true;
            LoadFailed = true;
            return false;
        }

        Text = _savedText;
        _loaded = true;
        return true;
    }

    /// <summary>Wahr, wenn der Text seit dem letzten erfolgreichen Speichern geaendert wurde.</summary>
    public bool HasUnsavedText => _loaded && Text != _savedText;

    /// <summary>Speichert einen noch nicht gespeicherten Text (z. B. vor dem Wechsel der Liste); false bei einem Fehler.</summary>
    public Task<bool> FlushAsync() => _loaded ? SaveCoreAsync() : Task.FromResult(true);

    /// <summary>Speichervorgaenge laufen nacheinander; jeder liest den aktuellen Text erst nach Erhalt der Sperre.</summary>
    private Task<bool> SaveCoreAsync()
    {
        var queued = SaveAfterAsync(_saveChain);
        _saveChain = queued;
        return queued;
    }

    private async Task<bool> SaveAfterAsync(Task previous)
    {
        await previous;
        return await SaveLockedAsync();
    }

    /// <summary>Faengt jeden Fehler ab, damit die Kette nie scheitert.</summary>
    private async Task<bool> SaveLockedAsync()
    {
        Failed = false;
        try
        {
            // Aendert sich der Text waehrend des Speicherns, wird der neuere Stand nachgefuehrt.
            while (Text != _savedText)
            {
                var text = Text;
                var hasNote = await _service.SaveAsync(_taskId, text, CancellationToken.None);
                _savedText = text;
                _hasNoteChanged(hasNote);
            }

            return true;
        }
        catch (Exception)
        {
            Failed = true;
            return false;
        }
    }
}
