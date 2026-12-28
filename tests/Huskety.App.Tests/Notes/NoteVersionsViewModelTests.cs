using Huskety.App.Application.Abstractions;
using Huskety.App.Application.Notes;
using Huskety.App.Resources;
using Huskety.App.Tests.Sync;
using Huskety.App.ViewModels.Tasks;

namespace Huskety.App.Tests.Notes;

public sealed class NoteVersionsViewModelTests
{
    private static readonly DateTimeOffset _now = new(2026, 12, 28, 10, 0, 0, TimeSpan.Zero);

    private readonly FakeSyncCredentials _credentials = new();
    private readonly FakeNoteVersionApi _api = new();
    private readonly FakeNoteVersionCounts _counts = new();
    private readonly FakeSyncService _sync = new();
    private readonly MemoryNoteService _notes = new() { Text = "Aktueller Text" };
    private readonly List<bool> _hasNote = [];
    private readonly NoteViewModel _note;

    public NoteVersionsViewModelTests()
    {
        var service = new NoteVersionService(_credentials, _api, _counts, _sync);
        _note = new NoteViewModel(Guid.CreateVersion7(), _notes, _hasNote.Add, service);
    }

    private NoteVersionsViewModel Versions => _note.Versions!;

    [Fact]
    public async Task OpenAsync_ZahlLokalVorhanden_ZeigtHinweisAuchOhneVerbindung()
    {
        _counts.Count = 2;
        _credentials.Available = false;

        await _note.OpenAsync();

        Assert.True(_note.HasVersions);
        Assert.Equal(Strings.Format(nameof(Strings.NoteVersionHintMany), 2), _note.VersionHintText);
    }

    [Fact]
    public async Task OpenAsync_EineFassung_ZeigtEinzahl()
    {
        _counts.Count = 1;

        await _note.OpenAsync();

        Assert.Equal(Strings.NoteVersionHintOne, _note.VersionHintText);
    }

    [Fact]
    public async Task OpenAsync_KeineFassung_ZeigtKeinenHinweis()
    {
        await _note.OpenAsync();

        Assert.False(_note.HasVersions);
    }

    [Fact]
    public async Task OpenCommand_Offline_ZeigtHinweisStattListe()
    {
        _credentials.Available = false;

        await Versions.OpenCommand.ExecuteAsync(null);

        Assert.True(Versions.IsOpen);
        Assert.Equal(Strings.NoteVersionsOffline, Versions.Message);
        Assert.False(Versions.HasSelection);
        Assert.False(Versions.RestoreCommand.CanExecute(null));
    }

    [Fact]
    public async Task OpenCommand_MitFassungen_WaehltNeuesteUndZeigtAktuellenText()
    {
        await _note.OpenAsync();
        _api.Versions.Add(FakeNoteVersionApi.Version("Zeile eins\nZeile zwei", _now));

        await Versions.OpenCommand.ExecuteAsync(null);

        Assert.Null(Versions.Message);
        Assert.Equal("Aktueller Text", Versions.CurrentText);
        Assert.Equal("Zeile eins", Versions.Selected!.FirstLine);
        Assert.Equal("Laptop", Versions.Selected.DeviceText);
        Assert.True(Versions.RestoreCommand.CanExecute(null));
    }

    [Fact]
    public async Task OpenCommand_UnbekanntesGeraet_ZeigtPlatzhalter()
    {
        _api.Versions.Add(FakeNoteVersionApi.Version("Text", _now, null));

        await Versions.OpenCommand.ExecuteAsync(null);

        Assert.Equal(Strings.NoteVersionUnknownDevice, Versions.Selected!.DeviceText);
    }

    [Fact]
    public async Task OpenCommand_KeineFassungen_ZeigtLeerHinweis()
    {
        await Versions.OpenCommand.ExecuteAsync(null);

        Assert.Equal(Strings.NoteVersionsEmpty, Versions.Message);
    }

    [Fact]
    public async Task RestoreCommand_Erfolg_SpeichertEntwurfVorherUndLaedtNotizNeu()
    {
        await _note.OpenAsync();
        _note.Text = "Entwurf";
        _api.Versions.Add(FakeNoteVersionApi.Version("Alte Fassung", _now));
        _api.OnRestore = () =>
        {
            _notes.Calls.Add("restore");
            _notes.Text = "Alte Fassung";
            _counts.Count = 1;
        };
        await Versions.OpenCommand.ExecuteAsync(null);

        await Versions.RestoreCommand.ExecuteAsync(null);

        Assert.False(Versions.IsOpen);
        Assert.Equal(["get", "save:Entwurf", "restore", "get"], _notes.Calls);
        Assert.Equal("Alte Fassung", _note.Text);
        Assert.Equal(2, _sync.Runs);
        Assert.Equal(1, _note.VersionCount);
        Assert.True(_hasNote[^1]);
    }

    [Fact]
    public async Task RestoreCommand_FassungAbgelaufen_BleibtOffenMitHinweis()
    {
        await _note.OpenAsync();
        _api.Versions.Add(FakeNoteVersionApi.Version("Alt", _now));
        _api.RestoreFailure = ApiFailure.NotFound;
        await Versions.OpenCommand.ExecuteAsync(null);

        await Versions.RestoreCommand.ExecuteAsync(null);

        Assert.True(Versions.IsOpen);
        Assert.Equal(Strings.NoteVersionsGone, Versions.Message);
        Assert.Equal("Aktueller Text", _note.Text);
    }

    [Fact]
    public async Task OpenCommand_WaehrendDesLadensGeschlossen_VerwirftSpaetesErgebnis()
    {
        _api.Versions.Add(FakeNoteVersionApi.Version("Alt", _now));
        _api.ListGate = new TaskCompletionSource();
        var open = Versions.OpenCommand.ExecuteAsync(null);

        Versions.CloseCommand.Execute(null);
        _api.ListGate.SetResult();
        await open;

        Assert.False(Versions.IsOpen);
        Assert.Empty(Versions.Items);
        Assert.False(Versions.HasSelection);
    }

    [Fact]
    public async Task OpenCommand_ZweimalGleichzeitig_ZeigtFassungenNurEinmal()
    {
        _api.Versions.Add(FakeNoteVersionApi.Version("Alt", _now));
        _api.ListGate = new TaskCompletionSource();
        var first = Versions.OpenCommand.ExecuteAsync(null);
        var second = Versions.OpenCommand.ExecuteAsync(null);

        _api.ListGate.SetResult();
        await Task.WhenAll(first, second);

        Assert.Single(Versions.Items);
        Assert.False(Versions.IsBusy);
    }

    [Fact]
    public async Task OpenAsync_DetailsErneutGeoeffnet_SchliesstAnsichtFassungen()
    {
        await Versions.OpenCommand.ExecuteAsync(null);

        await _note.OpenAsync();

        Assert.False(Versions.IsOpen);
    }

    [Fact]
    public void Versions_OhneDienst_GibtEsKeineAnsicht()
    {
        var note = new NoteViewModel(Guid.CreateVersion7(), _notes, _ => { });

        Assert.Null(note.Versions);
        Assert.False(note.HasVersions);
    }
}
