using Huskety.App.Application.Abstractions;
using Huskety.App.Application.Account;
using Huskety.App.Application.Import;
using Huskety.App.Resources;
using Huskety.App.Tests.Sync;
using Huskety.App.ViewModels.Settings;

namespace Huskety.App.Tests.Import;

/// <summary>US-702b: Kontowechsel waehrend des Imports verwirft Ergebnis und Meldung des vorherigen Kontos.</summary>
public sealed class ImportViewModelAccountChangeTests
{
    private readonly FakeAccount _account = new();
    private readonly FakeSyncCredentials _credentials = new();
    private readonly FakeImportApi _api = new();
    private readonly FakeImportFilePicker _picker = new();
    private readonly FakeSyncService _sync = new();

    private ImportViewModel Create() => new(new ImportService(_account, _credentials, _api, _sync, FakeLocalImportStore.Service()), _picker);

    [Fact]
    public async Task ConfirmImportCommand_KontoWechseltWaehrendRequest_VerwirftAntwortOhneAbgleich()
    {
        _api.Gate = new TaskCompletionSource();
        var viewModel = Create();
        await viewModel.ChooseFileCommand.ExecuteAsync(null);

        var running = viewModel.ConfirmImportCommand.ExecuteAsync(null);
        _credentials.Key = "server|ben";
        _api.Gate.SetResult();
        await running;

        Assert.Equal(0, _sync.Runs);
        Assert.False(viewModel.ShowSuccess);
        Assert.False(viewModel.ShowError);
        Assert.False(viewModel.IsBusy);
    }

    [Fact]
    public async Task ConfirmImportCommand_KontoWechseltUndTokenAbgelehnt_MarkiertNeueAnmeldungNichtAlsAbgelaufen()
    {
        _api.Gate = new TaskCompletionSource();
        _api.Failure = ApiFailure.Unauthorized;
        var viewModel = Create();
        await viewModel.ChooseFileCommand.ExecuteAsync(null);

        var running = viewModel.ConfirmImportCommand.ExecuteAsync(null);
        _credentials.Key = "server|ben";
        _api.Gate.SetResult();
        await running;

        Assert.False(_credentials.Expired);
    }

    [Fact]
    public async Task ConfirmImportCommand_KontoWechseltVorSperrung_ZeigtKeineAbgelaufenMeldung()
    {
        _api.Failure = ApiFailure.Unauthorized;
        var viewModel = Create();
        await viewModel.ChooseFileCommand.ExecuteAsync(null);

        _credentials.SwitchAfterGets = 2;
        await viewModel.ConfirmImportCommand.ExecuteAsync(null);

        Assert.False(_credentials.Expired);
        Assert.NotEqual(Strings.ImportSessionExpired, viewModel.Message);
    }

    [Fact]
    public async Task ConfirmImportCommand_KontoWechseltBeimLesenDerZugangsdaten_ImportiertNichts()
    {
        var viewModel = Create();
        await viewModel.ChooseFileCommand.ExecuteAsync(null);
        _credentials.OnGet = () =>
        {
            _credentials.Key = "server|ben";
            _account.Change(AccountState.SessionExpired);
            _account.Change(AccountState.SignedIn);
        };

        await viewModel.ConfirmImportCommand.ExecuteAsync(null);

        Assert.Empty(_api.Sent);
        Assert.Equal(0, _sync.Runs);
        Assert.False(viewModel.ShowSuccess);
        Assert.False(viewModel.ShowError);
    }

    [Fact]
    public async Task ConfirmImportCommand_KontoWechseltNachSperrung_ZeigtKeineAbgelaufenMeldung()
    {
        _api.Failure = ApiFailure.Unauthorized;
        var viewModel = Create();
        await viewModel.ChooseFileCommand.ExecuteAsync(null);
        _credentials.OnExpired = () => _credentials.SignInAs("server|ben");

        await viewModel.ConfirmImportCommand.ExecuteAsync(null);

        Assert.False(viewModel.ShowError);
        Assert.NotEqual(Strings.ImportSessionExpired, viewModel.Message);
    }

    [Fact]
    public async Task ConfirmImportCommand_EigeneSperrungLoestKontoaenderungAus_ZeigtAbgelaufenMeldung()
    {
        _api.Failure = ApiFailure.Unauthorized;
        var viewModel = Create();
        await viewModel.ChooseFileCommand.ExecuteAsync(null);
        _credentials.OnExpired = () => _account.Change(AccountState.SessionExpired);

        await viewModel.ConfirmImportCommand.ExecuteAsync(null);

        Assert.True(viewModel.ShowError);
        Assert.Equal(Strings.ImportSessionExpired, viewModel.Message);
    }

    [Fact]
    public async Task ConfirmImportCommand_KontoWechseltNachLetzterPruefung_ZeigtKeineMeldung()
    {
        var viewModel = Create();
        await viewModel.ChooseFileCommand.ExecuteAsync(null);
        var gets = 0;
        _credentials.OnGet = () =>
        {
            if (++gets == 3)
            {
                _account.Change(AccountState.SessionExpired);
                _account.Change(AccountState.SignedIn);
            }
        };

        await viewModel.ConfirmImportCommand.ExecuteAsync(null);

        Assert.False(viewModel.ShowSuccess);
        Assert.False(viewModel.ShowError);
        Assert.False(viewModel.IsBusy);
    }

    [Fact]
    public async Task ConfirmImportCommand_AbgleichSperrtKontoMit401_ZeigtTrotzdemErfolg()
    {
        var viewModel = Create();
        await viewModel.ChooseFileCommand.ExecuteAsync(null);
        var gets = 0;
        _credentials.OnGet = () =>
        {
            if (++gets == 3)
            {
                _credentials.Available = false;
                _account.Change(AccountState.SessionExpired);
            }
        };

        await viewModel.ConfirmImportCommand.ExecuteAsync(null);

        Assert.True(viewModel.ShowSuccess);
        Assert.False(viewModel.IsBusy);
    }

    [Fact]
    public async Task AccountChanged_SitzungAbgelaufenNachImport_VerwirftAlteMeldung()
    {
        var viewModel = Create();
        await viewModel.ChooseFileCommand.ExecuteAsync(null);
        await viewModel.ConfirmImportCommand.ExecuteAsync(null);
        Assert.True(viewModel.ShowSuccess);

        _account.Change(AccountState.SessionExpired);

        Assert.Equal(string.Empty, viewModel.Message);
        Assert.False(viewModel.ShowSuccess);
    }

    [Fact]
    public async Task AccountChanged_AbmeldenWaehrendRequest_BrichtAbOhneMeldung()
    {
        _api.Gate = new TaskCompletionSource();
        var viewModel = Create();
        await viewModel.ChooseFileCommand.ExecuteAsync(null);

        var running = viewModel.ConfirmImportCommand.ExecuteAsync(null);
        _account.Change(AccountState.LocalOnly);
        await running;

        Assert.Equal(0, _sync.Runs);
        Assert.False(viewModel.ShowSuccess);
        Assert.False(viewModel.ShowError);
        Assert.False(viewModel.IsBusy);
    }
}
