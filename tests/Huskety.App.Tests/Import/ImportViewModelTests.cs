using Huskety.App.Application.Account;
using Huskety.App.Application.Import;
using Huskety.App.Resources;
using Huskety.App.Tests.Sync;
using Huskety.App.ViewModels.Settings;
using Huskety.Contracts.Export;

namespace Huskety.App.Tests.Import;

/// <summary>US-702b: Knopf "Daten importieren" mit gefaelschtem Client: Bestaetigen, Abbrechen und Erfolg.</summary>
public sealed class ImportViewModelTests
{
    private readonly FakeAccount _account = new();
    private readonly FakeSyncCredentials _credentials = new();
    private readonly FakeImportApi _api = new();
    private readonly FakeImportFilePicker _picker = new();
    private readonly FakeSyncService _sync = new();
    private readonly FakeLocalImportStore _local = new();

    private ImportViewModel Create() =>
        new(new ImportService(_account, _credentials, _api, _sync, FakeLocalImportStore.Service(_local)), _picker);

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
    public async Task ConfirmImportCommand_LokalerModus_ImportiertOhneServerUndMeldetNeueDaten()
    {
        _account.Change(AccountState.LocalOnly);
        _picker.File = ImportFiles.Small();
        var viewModel = Create();
        var imported = 0;
        viewModel.DataImported += () => imported++;

        await viewModel.ChooseFileCommand.ExecuteAsync(null);
        Assert.Equal(Format(nameof(Strings.ImportConfirmTextLocal), 1, 2), viewModel.ConfirmText);
        await viewModel.ConfirmImportCommand.ExecuteAsync(null);

        Assert.Equal(Strings.ImportIntroLocal, viewModel.IntroText);
        Assert.Equal(1, _local.Imports);
        Assert.Equal(1, imported);
        Assert.Empty(_api.Sent);
        Assert.Equal(0, _sync.Runs);
        Assert.Equal(Format(nameof(Strings.ImportDone), 0, 1, 2, 0, 0, 0), viewModel.Message);
    }

    [Fact]
    public async Task ConfirmImportCommand_LokalerModusKaputteDatei_ZeigtFehlerUndSpeichertNichts()
    {
        _account.Change(AccountState.LocalOnly);
        var viewModel = Create();
        var imported = 0;
        viewModel.DataImported += () => imported++;
        await viewModel.ChooseFileCommand.ExecuteAsync(null);

        await viewModel.ConfirmImportCommand.ExecuteAsync(null);

        Assert.True(viewModel.ShowError);
        Assert.Equal(Strings.ImportInvalid, viewModel.Message);
        Assert.Equal((0, 0), (_local.Imports, imported));
    }

    [Fact]
    public async Task AccountChanged_AbmeldenWaehrendNachfrage_VerwirftDateiUndZeigtLokaleErklaerung()
    {
        var viewModel = Create();
        Assert.Equal(Strings.ImportIntro, viewModel.IntroText);
        await viewModel.ChooseFileCommand.ExecuteAsync(null);

        _account.Change(AccountState.LocalOnly);
        await viewModel.ConfirmImportCommand.ExecuteAsync(null);

        Assert.Equal(Strings.ImportIntroLocal, viewModel.IntroText);
        Assert.False(viewModel.IsConfirming);
        Assert.Empty(_api.Sent);
        Assert.Equal(0, _local.Imports);
    }

    [Fact]
    public async Task ConfirmImportCommand_SitzungAbgelaufenUndAnderesKonto_SendetAlteDateiNicht()
    {
        var viewModel = Create();
        await viewModel.ChooseFileCommand.ExecuteAsync(null);

        _account.Change(AccountState.SessionExpired);
        _credentials.Key = "server|berta";
        _account.Change(AccountState.SignedIn);
        await viewModel.ConfirmImportCommand.ExecuteAsync(null);

        Assert.False(viewModel.IsConfirming);
        Assert.Empty(_api.Sent);
    }

    [Fact]
    public async Task ConfirmImportCommand_KontoWechseltWaehrendAbgleich_ZeigtKeineErfolgsmeldung()
    {
        _sync.OnSyncNow = _ =>
        {
            _credentials.Key = "server|berta";
            return Task.CompletedTask;
        };
        var viewModel = Create();
        await viewModel.ChooseFileCommand.ExecuteAsync(null);

        await viewModel.ConfirmImportCommand.ExecuteAsync(null);

        Assert.False(viewModel.ShowSuccess);
        Assert.False(viewModel.ShowError);
        Assert.False(viewModel.IsBusy);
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
