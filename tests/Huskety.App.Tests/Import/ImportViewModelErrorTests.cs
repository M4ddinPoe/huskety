using System.Text;
using Huskety.App.Application.Abstractions;
using Huskety.App.Application.Account;
using Huskety.App.Application.Import;
using Huskety.App.Resources;
using Huskety.App.Tests.Sync;
using Huskety.App.ViewModels.Settings;
using Huskety.Contracts.Export;

namespace Huskety.App.Tests.Import;

/// <summary>US-702b: Knopf "Daten importieren" mit gefaelschtem Client: ungueltige Dateien, Serverfehler und Kontowechsel.</summary>
public sealed class ImportViewModelErrorTests
{
    private readonly FakeAccount _account = new();
    private readonly FakeSyncCredentials _credentials = new();
    private readonly FakeImportApi _api = new();
    private readonly FakeImportFilePicker _picker = new();
    private readonly FakeSyncService _sync = new();

    private ImportViewModel Create() => new(new ImportService(_account, _credentials, _api, _sync), _picker);

    [Theory]
    [InlineData("kein json")]
    [InlineData("""{"format":"anderes","formatVersion":1,"lists":[],"tasks":[]}""")]
    [InlineData("""{"format":"huskety-export","formatVersion":1,"lists":[]}""")]
    [InlineData("[]")]
    public async Task ChooseFileCommand_KeinExport_ZeigtUngueltigOhneNachfrage(string content)
    {
        _picker.File = Encoding.UTF8.GetBytes(content);
        var viewModel = Create();

        await viewModel.ChooseFileCommand.ExecuteAsync(null);

        Assert.False(viewModel.IsConfirming);
        Assert.Equal(Strings.ImportInvalid, viewModel.Message);
        Assert.Empty(_api.Sent);
    }

    [Fact]
    public async Task ChooseFileCommand_FremdeVersion_ZeigtVersionsfehlerOhneNachfrage()
    {
        _picker.File = ImportFiles.Valid(version: 2);
        var viewModel = Create();

        await viewModel.ChooseFileCommand.ExecuteAsync(null);

        Assert.False(viewModel.IsConfirming);
        Assert.Equal(Strings.ImportVersion, viewModel.Message);
    }

    [Fact]
    public async Task ChooseFileCommand_ZuGross_ZeigtGroessenfehlerOhneNachfrage()
    {
        _picker.File = new byte[ExportFormat.MaxImportBytes + 1];
        var viewModel = Create();

        await viewModel.ChooseFileCommand.ExecuteAsync(null);

        Assert.False(viewModel.IsConfirming);
        Assert.Equal(Strings.ImportTooLarge, viewModel.Message);
    }

    public static TheoryData<ApiFailure, string> Failures => new()
    {
        { ApiFailure.ImportInvalid, Strings.ImportInvalid },
        { ApiFailure.Validation, Strings.ImportInvalid },
        { ApiFailure.ImportVersion, Strings.ImportVersion },
        { ApiFailure.ImportTooLarge, Strings.ImportTooLarge },
        { ApiFailure.Network, Strings.ImportOffline },
        { ApiFailure.Unauthorized, Strings.ImportSessionExpired },
        { ApiFailure.Timeout, Strings.ImportFailed },
        { ApiFailure.PasswordChangeRequired, Strings.AccountPasswordChangeRequired },
        { ApiFailure.NotFound, Strings.ImportFailed },
        { ApiFailure.Other, Strings.ImportFailed },
    };

    [Theory]
    [MemberData(nameof(Failures))]
    public async Task ConfirmImportCommand_FehlerDesServers_ZeigtVerstaendlicheMeldungOhneAbgleich(ApiFailure failure, string expected)
    {
        _api.Failure = failure;
        var viewModel = Create();
        await viewModel.ChooseFileCommand.ExecuteAsync(null);

        await viewModel.ConfirmImportCommand.ExecuteAsync(null);

        Assert.True(viewModel.ShowError);
        Assert.Equal(expected, viewModel.Message);
        Assert.Equal(0, _sync.Runs);
        Assert.False(viewModel.IsConfirming);
    }

    [Fact]
    public async Task ConfirmImportCommand_TokenAbgelehnt_MarkiertAnmeldungAlsAbgelaufen()
    {
        _api.Failure = ApiFailure.Unauthorized;
        var viewModel = Create();
        await viewModel.ChooseFileCommand.ExecuteAsync(null);

        await viewModel.ConfirmImportCommand.ExecuteAsync(null);

        Assert.True(_credentials.Expired);
    }

    [Fact]
    public async Task ConfirmImportCommand_AnmeldungAbgelaufen_SendetNichtsUndBittetUmAnmeldung()
    {
        _account.Change(AccountState.SessionExpired);
        var viewModel = Create();
        await viewModel.ChooseFileCommand.ExecuteAsync(null);

        await viewModel.ConfirmImportCommand.ExecuteAsync(null);

        Assert.Empty(_api.Sent);
        Assert.Equal(Strings.ImportSessionExpired, viewModel.Message);
    }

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
    public async Task IsAvailable_SitzungAbgelaufenNachImport_VerwirftAlteMeldung()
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
    public async Task IsAvailable_AbmeldenWaehrendRequest_BrichtAbOhneMeldung()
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
