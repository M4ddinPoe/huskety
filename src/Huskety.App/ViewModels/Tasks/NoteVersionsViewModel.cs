using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Huskety.App.Application.Notes;
using Huskety.App.Resources;

namespace Huskety.App.ViewModels.Tasks;

/// <summary>
/// Die Ansicht "Fassungen" einer Notiz (US-407): oben die aufgehobenen Fassungen, darunter der Vergleich der gewaehlten
/// mit der aktuellen Notiz. Die Fassungen kommen nur vom Server; offline erscheint ein Hinweis statt der Liste.
/// </summary>
public sealed partial class NoteVersionsViewModel : ObservableObject
{
    private readonly Guid _taskId;
    private readonly INoteVersionService _service;
    private readonly NoteViewModel _note;
    private int _load;

    [ObservableProperty]
    private bool _isOpen;

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(RestoreCommand))]
    private bool _isBusy;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasMessage))]
    private string? _message;

    [ObservableProperty]
    private string _currentText = string.Empty;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasSelection))]
    [NotifyCanExecuteChangedFor(nameof(RestoreCommand))]
    private NoteVersionItemViewModel? _selected;

    public NoteVersionsViewModel(Guid taskId, INoteVersionService service, NoteViewModel note)
    {
        _taskId = taskId;
        _service = service;
        _note = note;
    }

    public ObservableCollection<NoteVersionItemViewModel> Items { get; } = [];

    public bool HasMessage => Message is not null;

    public bool HasSelection => Selected is not null;

    /// <summary>
    /// Oeffnet die Ansicht und laedt die Fassungen; "Aktuell" ist der Text, den die Notiz gerade zeigt.
    /// Nur das Ergebnis des juengsten Oeffnens wird gezeigt, ein aelteres oder nach dem Schliessen eintreffendes verfaellt.
    /// </summary>
    [RelayCommand]
    private async Task OpenAsync()
    {
        var load = ++_load;
        CurrentText = _note.Text;
        Items.Clear();
        Selected = null;
        Message = Strings.NoteVersionsLoading;
        IsOpen = true;
        IsBusy = true;
        try
        {
            var list = await _service.ListAsync(_taskId, CancellationToken.None);
            if (load == _load)
            {
                Show(list);
            }
        }
        catch (Exception)
        {
            if (load == _load)
            {
                Message = Strings.NoteVersionsFailed;
            }
        }
        finally
        {
            if (load == _load)
            {
                IsBusy = false;
            }
        }
    }

    [RelayCommand]
    private void Close()
    {
        _load++;
        IsOpen = false;
    }

    /// <summary>
    /// Speichert zuerst einen offenen Entwurf; der Dienst gleicht vor der Wiederherstellung ab, damit er auf dem Server
    /// als Fassung erhalten bleibt, statt die wiederhergestellte Notiz spaeter zu ueberschreiben.
    /// </summary>
    [RelayCommand(CanExecute = nameof(CanRestore))]
    private async Task RestoreAsync()
    {
        if (Selected is not { } version)
        {
            return;
        }

        IsBusy = true;
        try
        {
            await RestoreCoreAsync(version);
        }
        catch (Exception)
        {
            Message = Strings.NoteVersionsFailed;
        }
        finally
        {
            IsBusy = false;
        }
    }

    private async Task RestoreCoreAsync(NoteVersionItemViewModel version)
    {
        if (!await _note.FlushAsync())
        {
            Message = Strings.NoteVersionsFailed;
            return;
        }

        var status = await _service.RestoreAsync(_taskId, version.Id, CancellationToken.None);
        if (status != NoteVersionStatus.Ok)
        {
            Message = MessageOf(status);
            return;
        }

        IsOpen = false;
        await _note.ReloadAsync();
    }

    private void Show(NoteVersionList list)
    {
        foreach (var version in list.Versions)
        {
            Items.Add(new NoteVersionItemViewModel(version));
        }

        Selected = Items.FirstOrDefault();
        Message = list.Status == NoteVersionStatus.Ok ? EmptyMessage() : MessageOf(list.Status);
    }

    private string? EmptyMessage() => Items.Count == 0 ? Strings.NoteVersionsEmpty : null;

    private bool CanRestore() => Selected is not null && !IsBusy;

    private static string MessageOf(NoteVersionStatus status) => status switch
    {
        NoteVersionStatus.Offline => Strings.NoteVersionsOffline,
        NoteVersionStatus.NotFound => Strings.NoteVersionsGone,
        _ => Strings.NoteVersionsFailed,
    };
}
