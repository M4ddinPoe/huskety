using Huskety.App.Application.Abstractions;
using Huskety.App.Application.Scan;
using Huskety.App.Resources;
using Huskety.App.Tests.Ai;
using Huskety.App.Tests.Lists;
using Huskety.App.Tests.Sync;
using Huskety.App.ViewModels.Scan;

namespace Huskety.App.Tests.Scan;

public sealed class ScanViewModelFailureTests : IAsyncLifetime
{
    private readonly FakeSyncCredentials _credentials = new();
    private readonly FakeAiApi _ai = new() { AdminConfigured = true };
    private readonly FakeScanApi _api = new();
    private readonly FakeScanImagePreparer _preparer = new();
    private readonly FakeScanPhotoSource _photos = new();
    private ListFixture? _fixture;

    public static TheoryData<ApiFailure, string, bool> Failures() => new()
    {
        { ApiFailure.ImageTooLarge, Strings.ScanImageTooLarge, true },
        { ApiFailure.UnsupportedImage, Strings.ScanUnsupportedImage, true },
        { ApiFailure.Validation, Strings.ScanUnsupportedImage, true },
        { ApiFailure.AiNotConfigured, Strings.ScanNotConfigured, false },
        { ApiFailure.ScanLimit, Strings.ScanLimit, true },
        { ApiFailure.OutboundBlocked, Strings.ScanBlocked, true },
        { ApiFailure.AiUnauthorized, Strings.ScanAiUnauthorized, true },
        { ApiFailure.AiUnreachable, Strings.ScanAiUnreachable, true },
        { ApiFailure.Network, Strings.ScanOffline, false },
        { ApiFailure.Unauthorized, Strings.SessionExpiredDetail, true },
        { ApiFailure.Other, Strings.ScanFailed, true },
    };

    public async ValueTask InitializeAsync() => _fixture = await ListFixture.CreateAsync();

    public ValueTask DisposeAsync()
    {
        _fixture?.Dispose();
        return ValueTask.CompletedTask;
    }

    private ScanViewModel Create() => new(new ScanService(_credentials, _ai, _api, _preparer), _photos, _fixture!.TaskService);

    [Theory]
    [MemberData(nameof(Failures))]
    public async Task StartCommand_FehlerDesServers_ZeigtMeldungUndLeertFotoUndCache(ApiFailure failure, string expected, bool isError)
    {
        _api.Failure = failure;
        var viewModel = Create();

        await viewModel.StartCommand.ExecuteAsync(null);

        Assert.Equal(expected, viewModel.Message);
        Assert.Equal(isError, viewModel.ShowError);
        Assert.Equal(!isError, viewModel.ShowHint);
        Assert.False(viewModel.HasSuggestions);
        Assert.False(viewModel.IsBusy);
        AssertCleared();
    }

    [Fact]
    public async Task StartCommand_ScanGrenzeMitWartezeit_NenntMinuten()
    {
        _api.Failure = ApiFailure.ScanLimit;
        _api.RetryAfter = TimeSpan.FromSeconds(125);
        var viewModel = Create();

        await viewModel.StartCommand.ExecuteAsync(null);

        Assert.Equal(Strings.Format(nameof(Strings.ScanLimitMinutes), 3), viewModel.Message);
        AssertCleared();
    }

    [Theory]
    [InlineData(ScanImageError.Unreadable)]
    [InlineData(ScanImageError.TooLarge)]
    public async Task StartCommand_BildNichtVorbereitbar_SendetNichtsUndLeertFoto(ScanImageError error)
    {
        _preparer.Error = error;
        var viewModel = Create();

        await viewModel.StartCommand.ExecuteAsync(null);

        Assert.Empty(_api.Sent);
        Assert.True(viewModel.ShowError);
        Assert.Equal(error == ScanImageError.TooLarge ? Strings.ScanImageTooLarge : Strings.ScanImageUnreadable, viewModel.Message);
        AssertCleared();
    }

    [Fact]
    public async Task StartCommand_KeineFotoApp_ZeigtFehler()
    {
        _photos.Throws = new ScanPhotoUnavailableException();
        var viewModel = Create();

        await viewModel.StartCommand.ExecuteAsync(null);

        Assert.True(viewModel.ShowError);
        Assert.Equal(Strings.ScanNoPhotoApp, viewModel.Message);
        Assert.Empty(_api.Sent);
    }

    [Fact]
    public async Task CancelCommand_WaehrendDesSendens_BrichtAbOhneMeldungUndLeertFotoUndCache()
    {
        _api.Gate = new TaskCompletionSource();
        var viewModel = Create();
        var running = viewModel.StartCommand.ExecuteAsync(null);
        await WaitUntilAsync(() => _api.Sent.Count == 1);
        Assert.True(viewModel.IsBusy);
        Assert.Equal(Strings.ScanSending, viewModel.BusyText);
        Assert.False(viewModel.ShowChoices);

        viewModel.CancelCommand.Execute(null);
        await running;

        Assert.False(viewModel.IsBusy);
        Assert.Empty(viewModel.Message);
        Assert.False(viewModel.HasSuggestions);
        Assert.True(viewModel.ShowChoices);
        AssertCleared();
    }

    [Fact]
    public async Task CancelCommand_WaehrendDerPruefung_ZeigtErneutVersuchenOhneAuswahl()
    {
        _ai.GetGate = new TaskCompletionSource();
        var viewModel = Create();
        var running = viewModel.StartCommand.ExecuteAsync(null);
        await WaitUntilAsync(() => viewModel.IsBusy);
        Assert.Equal(Strings.ScanChecking, viewModel.BusyText);

        viewModel.CancelCommand.Execute(null);
        _ai.GetGate.SetResult();
        await running;

        Assert.False(viewModel.IsBusy);
        Assert.False(viewModel.ShowChoices);
        Assert.True(viewModel.ShowRetry);
        Assert.Empty(viewModel.Message);
        Assert.Equal(0, _photos.Calls);
    }

    [Fact]
    public async Task IsSelected_SeiteVerlassenWaehrendDesSendens_BrichtAbUndLeertFotoUndCache()
    {
        _api.Gate = new TaskCompletionSource();
        var viewModel = Create();
        viewModel.IsSelected = true;
        var running = viewModel.StartCommand.ExecuteAsync(null);
        await WaitUntilAsync(() => _api.Sent.Count == 1);

        viewModel.IsSelected = false;
        await running;

        Assert.False(viewModel.IsBusy);
        AssertCleared();
    }

    [Fact]
    public async Task PickImageCommand_WaehrendEinScanLaeuft_StartetKeinenZweiten()
    {
        _api.Gate = new TaskCompletionSource();
        var viewModel = Create();
        var running = viewModel.StartCommand.ExecuteAsync(null);
        await WaitUntilAsync(() => _api.Sent.Count == 1);

        await viewModel.PickImageCommand.ExecuteAsync(null);
        _api.Gate.SetResult();
        await running;

        Assert.Equal(1, _photos.Calls);
        Assert.Equal(2, viewModel.Suggestions.Count);
    }

    private static async Task WaitUntilAsync(Func<bool> condition)
    {
        for (var attempt = 0; attempt < 200 && !condition(); attempt++)
        {
            await Task.Delay(10, TestContext.Current.CancellationToken);
        }

        Assert.True(condition());
    }

    private void AssertCleared()
    {
        var photo = Assert.Single(_photos.Handed);
        Assert.All(photo.Bytes, value => Assert.Equal(0, value));
        Assert.Equal(1, _photos.Released);
        Assert.All(_api.Sent, image => Assert.All(image, value => Assert.Equal(0, value)));
    }
}
