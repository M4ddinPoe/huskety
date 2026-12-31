using System.Text;
using Huskety.App.Application.Abstractions;
using Huskety.App.Application.Account;
using Huskety.App.Application.Import;
using Huskety.App.Resources;
using Huskety.App.Tests.Sync;
using Huskety.App.ViewModels.Settings;
using Huskety.Contracts.Export;

namespace Huskety.App.Tests.Import;

/// <summary>US-702b: Knopf "Daten importieren" mit gefaelschtem Client: Bestaetigen, Abbrechen, Erfolg und jeder Fehler.</summary>
public sealed class ImportViewModelTests
{
    private readonly FakeAccount _account = new();
    private readonly FakeSyncCredentials _credentials = new();
    private readonly FakeImportApi _api = new();
    private readonly FakeImportFilePicker _picker = new();
    private readonly FakeSyncService _sync = new();

    private ImportViewModel Create() => new(new ImportService(_account, _credentials, _api, _sync), _picker);

    private static string Format(string name, params object[] values) => Strings.Format(name, values);

    [Fact]
    public async Task ChooseFileCommand_GueltigeDatei_FragtMitZahlenAusDerDateiNachOhneZuSenden()
    {
        var viewModel = Create();

        await viewModel.ChooseFileCommand.ExecuteAsync(null);

        Assert.True(viewModel.IsConfirming);
        Assert.Equal(Format(nameof(Strings.ImportConfirmText), 2, 3), viewModel.ConfirmText);
        Assert.Equal(ExportFormat.MaxImportBytes, _picker.MaxBytes);
        Assert.Empty(_api.Sent);
        Assert.False(viewModel.ShowError);
        Assert.False(viewModel.IsBusy);
    }

    [Fact]
    public async Task ConfirmImportCommand_Erfolg_SendetDateiGleichtAbUndZeigtZahlenAusDerAntwort()
    {
        var viewModel = Create();
        await viewModel.ChooseFileCommand.ExecuteAsync(null);

        await viewModel.ConfirmImportCommand.ExecuteAsync(null);

        Assert.Equal(ImportFiles.Valid(), Assert.Single(_api.Sent));
        Assert.Equal(1, _sync.Runs);
        Assert.True(viewModel.ShowSuccess);
        Assert.Equal(Format(nameof(Strings.ImportDone), 1, 2, 5, 0, 1, 3), viewModel.Message);
        Assert.False(viewModel.IsConfirming);
        Assert.False(viewModel.IsBusy);
    }

    [Fact]
    public async Task CancelImportCommand_NachNachfrage_SendetNichtsUndZeigtNichts()
    {
        var viewModel = Create();
        await viewModel.ChooseFileCommand.ExecuteAsync(null);

        viewModel.CancelImportCommand.Execute(null);
        await viewModel.ConfirmImportCommand.ExecuteAsync(null);

        Assert.False(viewModel.IsConfirming);
        Assert.Empty(_api.Sent);
        Assert.Equal(0, _sync.Runs);
        Assert.False(viewModel.ShowSuccess);
        Assert.False(viewModel.ShowError);
    }

    [Fact]
    public async Task ChooseFileCommand_DateiauswahlAbgebrochen_ZeigtNichts()
    {
        _picker.File = null;
        var viewModel = Create();

        await viewModel.ChooseFileCommand.ExecuteAsync(null);

        Assert.False(viewModel.IsConfirming);
        Assert.False(viewModel.ShowError);
        Assert.Empty(_api.Sent);
    }

    [Fact]
    public async Task ChooseFileCommand_DateiNichtLesbar_ZeigtFehler()
    {
        _picker.Error = new IOException("denied");
        var viewModel = Create();

        await viewModel.ChooseFileCommand.ExecuteAsync(null);

        Assert.True(viewModel.ShowError);
        Assert.Equal(Strings.ImportReadFailed, viewModel.Message);
        Assert.False(viewModel.IsBusy);
    }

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
    public async Task ConfirmImportCommand_Doppelklick_SendetNurEinmal()
    {
        _api.Gate = new TaskCompletionSource();
        var viewModel = Create();
        await viewModel.ChooseFileCommand.ExecuteAsync(null);

        var first = viewModel.ConfirmImportCommand.ExecuteAsync(null);
        Assert.True(viewModel.IsBusy);
        var second = viewModel.ConfirmImportCommand.ExecuteAsync(null);
        _api.Gate.SetResult();
        await Task.WhenAll(first, second);

        Assert.Single(_api.Sent);
        Assert.Equal(1, _sync.Runs);
    }

    [Fact]
    public void IsAvailable_LokalerModus_KnopfAusgeblendet()
    {
        _account.Change(AccountState.LocalOnly);

        Assert.False(Create().IsAvailable);
    }

    [Fact]
    public async Task IsAvailable_AbmeldenWaehrendNachfrage_BlendetAusUndVerwirftDatei()
    {
        var viewModel = Create();
        Assert.True(viewModel.IsAvailable);
        await viewModel.ChooseFileCommand.ExecuteAsync(null);

        _account.Change(AccountState.LocalOnly);
        await viewModel.ConfirmImportCommand.ExecuteAsync(null);

        Assert.False(viewModel.IsAvailable);
        Assert.False(viewModel.IsConfirming);
        Assert.Empty(_api.Sent);
    }

    [Fact]
    public async Task ChooseFileCommand_NachErfolg_EntferntAlteMeldung()
    {
        var viewModel = Create();
        await viewModel.ChooseFileCommand.ExecuteAsync(null);
        await viewModel.ConfirmImportCommand.ExecuteAsync(null);

        await viewModel.ChooseFileCommand.ExecuteAsync(null);

        Assert.False(viewModel.ShowSuccess);
        Assert.True(viewModel.IsConfirming);
    }
}
