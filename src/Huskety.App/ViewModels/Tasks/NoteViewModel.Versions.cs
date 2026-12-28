using CommunityToolkit.Mvvm.ComponentModel;
using Huskety.App.Application.Notes;
using Huskety.App.Resources;

namespace Huskety.App.ViewModels.Tasks;

/// <summary>Hinweis "Andere Fassung vorhanden" unter der Notiz (US-407). Die Zahl kommt lokal und stimmt auch offline.</summary>
public sealed partial class NoteViewModel
{
    private readonly INoteVersionService? _versionService;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasVersions))]
    [NotifyPropertyChangedFor(nameof(VersionHintText))]
    private int _versionCount;

    public NoteViewModel(Guid taskId, INoteService service, Action<bool> hasNoteChanged, INoteVersionService? versions)
        : this(taskId, service, hasNoteChanged)
    {
        _versionService = versions;
        Versions = versions is null ? null : new NoteVersionsViewModel(taskId, versions, this);
    }

    /// <summary>Die Ansicht "Fassungen"; null ohne Dienst fuer Fassungen.</summary>
    public NoteVersionsViewModel? Versions { get; }

    public bool HasVersions => VersionCount > 0 && Versions is not null;

    /// <summary>"Es gibt 1 andere Fassung" bzw. "Es gibt 2 andere Fassungen".</summary>
    public string VersionHintText => VersionCount == 1
        ? Strings.NoteVersionHintOne
        : Strings.Format(nameof(Strings.NoteVersionHintMany), VersionCount);

    /// <summary>Liest die lokal bekannte Zahl der Fassungen neu. Ein Lesefehler blendet den Hinweis nur aus.</summary>
    public async Task RefreshVersionCountAsync()
    {
        if (_versionService is null)
        {
            return;
        }

        try
        {
            VersionCount = await _versionService.CountAsync(_taskId, CancellationToken.None);
        }
        catch (Exception)
        {
            VersionCount = 0;
        }
    }

    /// <summary>Laedt die Notiz nach einer Wiederherstellung neu aus der lokalen Datenbank und aktualisiert die Zahl der Fassungen.</summary>
    public async Task ReloadAsync()
    {
        if (await FlushAsync())
        {
            _loaded = false;
            if (await LoadAsync())
            {
                IsPreview = !string.IsNullOrWhiteSpace(Text);
                _hasNoteChanged(!string.IsNullOrWhiteSpace(Text));
            }
        }

        await RefreshVersionCountAsync();
    }
}
