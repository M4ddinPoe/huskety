using Huskety.App.Application.Abstractions;
using Huskety.App.Application.Scan;
using Huskety.App.Resources;
using Huskety.App.Tests.Ai;
using Huskety.App.Tests.Lists;
using Huskety.App.Tests.Sync;
using Huskety.App.ViewModels.Scan;

namespace Huskety.App.Tests.Scan;

public sealed class ScanViewModelTests : IAsyncLifetime
{
    private readonly FakeSyncCredentials _credentials = new();
    private readonly FakeAiApi _ai = new() { AdminConfigured = true };
    private readonly FakeScanApi _api = new();
    private readonly FakeScanImagePreparer _preparer = new();
    private readonly FakeScanPhotoSource _photos = new();
    private ListFixture? _fixture;

    public async ValueTask InitializeAsync() => _fixture = await ListFixture.CreateAsync();

    public ValueTask DisposeAsync()
    {
        _fixture?.Dispose();
        return ValueTask.CompletedTask;
    }

    private ScanViewModel Create() => new(new ScanService(_credentials, _ai, _api, _preparer), _photos, _fixture!.TaskService);

    [Fact]
    public async Task StartCommand_DesktopMitKiZugang_WaehltBildUndZeigtVorschlaege()
    {
        var viewModel = Create();

        await viewModel.StartCommand.ExecuteAsync(null);

        Assert.Equal(1, _photos.Calls);
        Assert.Equal(["Milch kaufen", "Oma anrufen"], viewModel.Suggestions.Select(item => item.Title));
        Assert.True(viewModel.Suggestions[0].HasDue);
        Assert.False(viewModel.Suggestions[1].HasDue);
        Assert.True(viewModel.HasSuggestions);
        Assert.False(viewModel.ShowError);
        Assert.False(viewModel.IsBusy);
        Assert.False(viewModel.ShowChoices);
    }

    [Fact]
    public async Task StartCommand_Erfolg_SendetVorbereitetesBildUndLeertFotoUndCache()
    {
        var viewModel = Create();

        await viewModel.StartCommand.ExecuteAsync(null);

        Assert.Equal([0xFF, 0xD8, 1, 2, 3, 4], Assert.Single(_api.SentCopies));
        AssertCleared();
    }

    [Fact]
    public async Task StartCommand_MitKamera_ZeigtAuswahlOhneGleichZuScannen()
    {
        _photos.CanTakePhoto = true;
        var viewModel = Create();

        await viewModel.StartCommand.ExecuteAsync(null);

        Assert.Equal(0, _photos.Calls);
        Assert.True(viewModel.ShowChoices);
        Assert.True(viewModel.CanTakePhoto);

        await viewModel.TakePhotoCommand.ExecuteAsync(null);

        Assert.Equal(2, viewModel.Suggestions.Count);
        AssertCleared();
    }

    [Fact]
    public async Task StartCommand_StartetSeite()
    {
        var viewModel = Create();
        var requested = 0;
        viewModel.SelectRequested += () => requested++;

        await viewModel.StartCommand.ExecuteAsync(null);

        Assert.Equal(1, requested);
    }

    [Fact]
    public async Task StartCommand_LokalerModus_ZeigtHinweisStattScan()
    {
        _credentials.Available = false;
        var viewModel = Create();

        await viewModel.StartCommand.ExecuteAsync(null);

        Assert.Equal(0, _photos.Calls);
        Assert.True(viewModel.ShowHint);
        Assert.Equal(Strings.ScanLocalMode, viewModel.Message);
        Assert.False(viewModel.ShowChoices);
    }

    [Fact]
    public async Task StartCommand_OhneVerbindung_ZeigtHinweisStattScan()
    {
        _ai.GetFailure = ApiFailure.Network;
        var viewModel = Create();

        await viewModel.StartCommand.ExecuteAsync(null);

        Assert.Equal(0, _photos.Calls);
        Assert.True(viewModel.ShowHint);
        Assert.Equal(Strings.ScanOffline, viewModel.Message);
        Assert.False(viewModel.ShowChoices);
    }

    [Fact]
    public async Task StartCommand_OhneKiZugang_ZeigtHinweisStattScan()
    {
        _ai.AdminConfigured = false;
        var viewModel = Create();

        await viewModel.StartCommand.ExecuteAsync(null);

        Assert.Equal(0, _photos.Calls);
        Assert.True(viewModel.ShowHint);
        Assert.Equal(Strings.ScanNotConfigured, viewModel.Message);
        Assert.False(viewModel.ShowChoices);
    }

    [Fact]
    public async Task StartCommand_AnmeldungAbgelaufen_ZeigtFehlerUndMarkiertAbgelaufen()
    {
        _ai.GetFailure = ApiFailure.Unauthorized;
        var viewModel = Create();

        await viewModel.StartCommand.ExecuteAsync(null);

        Assert.Equal(0, _photos.Calls);
        Assert.True(viewModel.ShowError);
        Assert.True(_credentials.Expired);
    }

    [Fact]
    public async Task StartCommand_NutzerBrichtAuswahlAb_SendetNichtsUndZeigtNichts()
    {
        _photos.UserCancels = true;
        var viewModel = Create();

        await viewModel.StartCommand.ExecuteAsync(null);

        Assert.Empty(_api.Sent);
        Assert.Empty(viewModel.Message);
        Assert.False(viewModel.HasSuggestions);
        Assert.True(viewModel.ShowChoices);
    }

    [Fact]
    public async Task StartCommand_KeineVorschlaege_ZeigtNichtsErkanntStattAuswahl()
    {
        _api.Items = [];
        var viewModel = Create();

        await viewModel.StartCommand.ExecuteAsync(null);

        Assert.True(viewModel.NothingFound);
        Assert.False(viewModel.ShowChoices);
        Assert.False(viewModel.HasSuggestions);
        Assert.Empty(viewModel.Message);
        AssertCleared();
    }

    [Fact]
    public async Task RescanCommand_NachNichtsErkanntAmDesktop_WaehltGleichNeuesBild()
    {
        _api.Items = [];
        var viewModel = Create();
        await viewModel.StartCommand.ExecuteAsync(null);
        _api.Items = [new("Brot", null)];

        await viewModel.RescanCommand.ExecuteAsync(null);

        Assert.Equal(2, _photos.Calls);
        Assert.False(viewModel.NothingFound);
        Assert.Equal("Brot", Assert.Single(viewModel.Suggestions).Title);
    }

    [Fact]
    public async Task RescanCommand_NachNichtsErkanntMitKamera_ZeigtWiederDieAuswahl()
    {
        _photos.CanTakePhoto = true;
        _api.Items = [];
        var viewModel = Create();
        await viewModel.StartCommand.ExecuteAsync(null);
        await viewModel.TakePhotoCommand.ExecuteAsync(null);
        Assert.True(viewModel.NothingFound);

        await viewModel.RescanCommand.ExecuteAsync(null);

        Assert.False(viewModel.NothingFound);
        Assert.True(viewModel.ShowChoices);
        Assert.Equal(1, _photos.Calls);
    }

    private void AssertCleared()
    {
        var photo = Assert.Single(_photos.Handed);
        Assert.All(photo.Bytes, value => Assert.Equal(0, value));
        Assert.Equal(1, _photos.Released);
        Assert.All(_api.Sent, image => Assert.All(image, value => Assert.Equal(0, value)));
    }
}
