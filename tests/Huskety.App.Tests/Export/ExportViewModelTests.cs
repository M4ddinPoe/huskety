using System.Text.Json;
using Huskety.App.Application.Abstractions;
using Huskety.App.Application.Account;
using Huskety.App.Application.Export;
using Huskety.App.Infrastructure.Export;
using Huskety.App.Resources;
using Huskety.App.Tests.Lists;
using Huskety.App.Tests.Sync;
using Huskety.App.ViewModels.Settings;
using Huskety.Contracts.Export;

namespace Huskety.App.Tests.Export;

/// <summary>US-701b: Knopf "Daten exportieren" mit gefaelschtem Client und Speichern-Dialog.</summary>
public sealed class ExportViewModelTests : IAsyncLifetime
{
    private readonly FakeAccount _account = new();
    private readonly FakeSyncCredentials _credentials = new();
    private readonly FakeExportApi _api = new();
    private readonly FakeExportFileSaver _saver = new();
    private ListFixture? _fixture;
    private CountingLocalExportSource? _local;

    public async ValueTask InitializeAsync()
    {
        _fixture = await ListFixture.CreateAsync();
        _local = new CountingLocalExportSource(new LocalExportSource(_fixture.Connections));
    }

    public ValueTask DisposeAsync()
    {
        _fixture?.Dispose();
        return ValueTask.CompletedTask;
    }

    private ExportViewModel Create() =>
        new(new ExportService(_account, _credentials, _api, _local!, _fixture!.Clock), _saver);

    [Fact]
    public async Task ExportCommand_MitKonto_SpeichertExportVomServerUnterDateinamenAusUs701a()
    {
        var viewModel = Create();

        await viewModel.ExportCommand.ExecuteAsync(null);

        var (fileName, content) = Assert.Single(_saver.Saved);
        Assert.Equal("huskety-export-2026-03-01.json", fileName);
        ExportSchema.AssertValid(content);
        var export = JsonSerializer.Deserialize<HusketyExport>(content, JsonSerializerOptions.Web)!;
        Assert.Equal("Vom Server", Assert.Single(export.Tasks).Title);
        Assert.Equal(0, _local!.Calls);
        Assert.True(viewModel.ShowSuccess);
        Assert.Equal(Strings.ExportSaved, viewModel.Message);
        Assert.False(viewModel.ShowError);
        Assert.False(viewModel.IsBusy);
    }

    [Theory]
    [InlineData("huskety-export-2026-12-25.json", "huskety-export-2026-12-25.json")]
    [InlineData("../evil.json", "huskety-export-2026-03-01.json")]
    public async Task ExportCommand_MitKonto_NimmtDateinamenDesServersNurImFormatUs701a(string serverName, string expected)
    {
        _api.FileName = serverName;
        var viewModel = Create();

        await viewModel.ExportCommand.ExecuteAsync(null);

        Assert.Equal(expected, Assert.Single(_saver.Saved).FileName);
    }

    [Fact]
    public async Task ExportCommand_LokalerModus_ErzeugtExportAusSqlite()
    {
        _account.Change(AccountState.LocalOnly);
        var viewModel = Create();

        await viewModel.ExportCommand.ExecuteAsync(null);

        Assert.Equal(0, _api.Calls);
        Assert.Equal(1, _local!.Calls);
        ExportSchema.AssertValid(Assert.Single(_saver.Saved).Content);
        Assert.True(viewModel.ShowSuccess);
    }

    [Fact]
    public async Task ExportCommand_MitKontoOhneVerbindung_ZeigtHinweisStattLokalemExport()
    {
        _api.Failure = ApiFailure.Network;
        var viewModel = Create();

        await viewModel.ExportCommand.ExecuteAsync(null);

        Assert.Equal(0, _saver.Calls);
        Assert.Equal(0, _local!.Calls);
        Assert.True(viewModel.ShowError);
        Assert.Equal(Strings.ExportOffline, viewModel.Message);
    }

    [Theory]
    [InlineData(ApiFailure.Other)]
    [InlineData(ApiFailure.NotFound)]
    public async Task ExportCommand_FehlerDesServers_ZeigtFehlerOhneDialog(ApiFailure failure)
    {
        _api.Failure = failure;
        var viewModel = Create();

        await viewModel.ExportCommand.ExecuteAsync(null);

        Assert.Equal(0, _saver.Calls);
        Assert.True(viewModel.ShowError);
        Assert.Equal(Strings.ExportFailed, viewModel.Message);
    }

    [Fact]
    public async Task ExportCommand_FremdesFormatVomServer_ZeigtFehlerOhneDialog()
    {
        _api.Export = _api.Export with { FormatVersion = 2 };
        var viewModel = Create();

        await viewModel.ExportCommand.ExecuteAsync(null);

        Assert.Equal(0, _saver.Calls);
        Assert.Equal(Strings.ExportFailed, viewModel.Message);
    }

    [Fact]
    public async Task ExportCommand_TokenAbgelehnt_MarkiertAnmeldungAlsAbgelaufen()
    {
        _api.Failure = ApiFailure.Unauthorized;
        var viewModel = Create();

        await viewModel.ExportCommand.ExecuteAsync(null);

        Assert.True(_credentials.Expired);
        Assert.Equal(0, _saver.Calls);
        Assert.Equal(Strings.ExportSessionExpired, viewModel.Message);
    }

    [Fact]
    public async Task ExportCommand_AnmeldungAbgelaufen_ZeigtHinweisOhneServerUndOhneLokalenExport()
    {
        _account.Change(AccountState.SessionExpired);
        var viewModel = Create();

        await viewModel.ExportCommand.ExecuteAsync(null);

        Assert.Equal((0, 0, 0), (_api.Calls, _local!.Calls, _saver.Calls));
        Assert.True(viewModel.ShowError);
        Assert.Equal(Strings.ExportSessionExpired, viewModel.Message);
    }

    [Fact]
    public async Task ExportCommand_DialogAbgebrochen_ZeigtKeineMeldung()
    {
        _saver.Cancel = true;
        var viewModel = Create();

        await viewModel.ExportCommand.ExecuteAsync(null);

        Assert.Equal(1, _saver.Calls);
        Assert.False(viewModel.ShowSuccess);
        Assert.False(viewModel.ShowError);
    }

    [Fact]
    public async Task ExportCommand_SchreibenScheitert_ZeigtFehler()
    {
        _saver.Error = new IOException("disk full");
        var viewModel = Create();

        await viewModel.ExportCommand.ExecuteAsync(null);

        Assert.True(viewModel.ShowError);
        Assert.Equal(Strings.ExportWriteFailed, viewModel.Message);
        Assert.False(viewModel.IsBusy);
    }

    [Fact]
    public async Task ExportCommand_UnerwarteterFehlerDesDialogs_ZeigtFehler()
    {
        _saver.Error = new InvalidOperationException("no storage provider");
        var viewModel = Create();

        await viewModel.ExportCommand.ExecuteAsync(null);

        Assert.Equal(Strings.ExportWriteFailed, viewModel.Message);
    }

    [Fact]
    public async Task ExportCommand_Doppelklick_ExportiertNurEinmal()
    {
        _api.Gate = new TaskCompletionSource();
        var viewModel = Create();

        var first = viewModel.ExportCommand.ExecuteAsync(null);
        Assert.True(viewModel.IsBusy);
        Assert.False(viewModel.ExportCommand.CanExecute(null));
        var second = viewModel.ExportCommand.ExecuteAsync(null);
        _api.Gate.SetResult();
        await Task.WhenAll(first, second);

        Assert.Equal(1, _api.Calls);
        Assert.Single(_saver.Saved);
        Assert.False(viewModel.IsBusy);
    }

    [Fact]
    public async Task ExportCommand_NachFehlerErfolg_ErsetztFehlerDurchErfolg()
    {
        _api.Failure = ApiFailure.Network;
        var viewModel = Create();
        await viewModel.ExportCommand.ExecuteAsync(null);
        _api.Failure = ApiFailure.None;

        await viewModel.ExportCommand.ExecuteAsync(null);

        Assert.True(viewModel.ShowSuccess);
        Assert.False(viewModel.ShowError);
    }
}
