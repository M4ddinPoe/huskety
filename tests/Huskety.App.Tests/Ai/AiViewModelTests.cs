using Huskety.App.Application.Abstractions;
using Huskety.App.Application.Ai;
using Huskety.App.Resources;
using Huskety.App.Tests.Sync;
using Huskety.App.ViewModels.Settings;
using Huskety.Contracts;

namespace Huskety.App.Tests.Ai;

public sealed class AiViewModelTests
{
    private const string _baseUrl = "https://ai.example.org/v1";

    private readonly FakeSyncCredentials _credentials = new();
    private readonly FakeAiApi _api = new();

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    private AiViewModel Create() => new(new AiAccessService(_credentials, _api));

    [Fact]
    public async Task LoadAsync_EigenerZugang_FuelltFormularOhneSchluessel()
    {
        _api.Stored = new AccountAiResponse(_baseUrl, "vision-model", true, AiSources.Own);
        var viewModel = Create();

        await viewModel.LoadAsync(Token);

        Assert.Equal(_baseUrl, viewModel.BaseUrl);
        Assert.Equal("vision-model", viewModel.Model);
        Assert.Equal(string.Empty, viewModel.ApiKey);
        Assert.True(viewModel.HasKey);
        Assert.True(viewModel.HasOwn);
        Assert.Equal(Strings.AiKeyStored, viewModel.KeyHint);
        Assert.Equal(Strings.AiSourceOwn, viewModel.SourceText);
        Assert.False(viewModel.ShowError);
    }

    [Theory]
    [InlineData(true, AiSource.Admin)]
    [InlineData(false, AiSource.None)]
    public async Task LoadAsync_OhneEigenenZugang_ZeigtGeltendenZugangOhneMeldung(bool adminConfigured, AiSource expected)
    {
        _api.AdminConfigured = adminConfigured;
        var viewModel = Create();

        await viewModel.LoadAsync(Token);

        Assert.Equal(expected, viewModel.Source);
        Assert.Equal(AiTexts.SourceText(expected), viewModel.SourceText);
        Assert.False(viewModel.HasOwn);
        Assert.Equal(Strings.AiKeyOptional, viewModel.KeyHint);
        Assert.False(viewModel.ShowError);
        Assert.False(viewModel.ShowSuccess);
    }

    [Fact]
    public async Task LoadAsync_ServerNichtErreichbar_ZeigtOffline()
    {
        _api.GetFailure = ApiFailure.Network;
        var viewModel = Create();

        await viewModel.LoadAsync(Token);

        Assert.True(viewModel.ShowError);
        Assert.Equal(Strings.AccountOffline, viewModel.Message);
    }

    [Fact]
    public async Task SaveCommand_Erfolg_SpeichertNormalisiertUndLeertSchluessel()
    {
        var viewModel = Create();
        viewModel.BaseUrl = " " + _baseUrl + "/ ";
        viewModel.Model = " vision-model ";
        viewModel.ApiKey = "sk-test";

        await viewModel.SaveCommand.ExecuteAsync(null);

        var put = Assert.Single(_api.Puts);
        Assert.Equal(new AccountAiRequest(_baseUrl, "vision-model", "sk-test"), put);
        Assert.True(viewModel.ShowSuccess);
        Assert.Equal(Strings.AiSaved, viewModel.Message);
        Assert.Equal(string.Empty, viewModel.ApiKey);
        Assert.True(viewModel.HasKey);
        Assert.Equal(AiSource.Own, viewModel.Source);
        Assert.False(viewModel.IsBusy);
    }

    [Fact]
    public async Task SaveCommand_OhneNeuenSchluessel_BehaeltGespeichertenSchluessel()
    {
        _api.Stored = new AccountAiResponse(_baseUrl, "alt", true, AiSources.Own);
        var viewModel = Create();
        await viewModel.LoadAsync(Token);
        viewModel.Model = "neu";

        await viewModel.SaveCommand.ExecuteAsync(null);

        Assert.Null(Assert.Single(_api.Puts).ApiKey);
        Assert.True(viewModel.HasKey);
        Assert.Equal("neu", viewModel.Model);
    }

    [Theory]
    [InlineData("keine-adresse", "vision-model", "", AiStatus.InvalidBaseUrl)]
    [InlineData("https://ai.example.org/v1?x=1", "vision-model", "", AiStatus.InvalidBaseUrl)]
    [InlineData(_baseUrl, "", "", AiStatus.InvalidModel)]
    [InlineData(_baseUrl, "mit leerzeichen", "", AiStatus.InvalidModel)]
    [InlineData(_baseUrl, "vision-model", "sk mit leerzeichen", AiStatus.InvalidKey)]
    public async Task SaveCommand_UngueltigeEingabe_ZeigtMeldungOhneAufruf(string baseUrl, string model, string key, AiStatus expected)
    {
        var viewModel = Create();
        viewModel.BaseUrl = baseUrl;
        viewModel.Model = model;
        viewModel.ApiKey = key;

        await viewModel.SaveCommand.ExecuteAsync(null);

        Assert.Empty(_api.Calls);
        Assert.True(viewModel.ShowError);
        Assert.Equal(AiTexts.MessageFor(expected), viewModel.Message);
        Assert.Equal(baseUrl, viewModel.BaseUrl);
    }

    [Fact]
    public async Task SaveCommand_EigeneZugaengeAbgeschaltet_ZeigtOwnAiDisabled()
    {
        _api.PutFailure = ApiFailure.OwnAiDisabled;
        var viewModel = Create();
        viewModel.BaseUrl = _baseUrl;
        viewModel.Model = "vision-model";

        await viewModel.SaveCommand.ExecuteAsync(null);

        Assert.True(viewModel.ShowError);
        Assert.Equal(Strings.AiErrorOwnDisabled, viewModel.Message);
        Assert.Equal(_baseUrl, viewModel.BaseUrl);
    }

    [Fact]
    public async Task LoadAsync_EndetNachSpeichern_UeberschreibtGespeichertenStandNicht()
    {
        _api.Stored = new AccountAiResponse(_baseUrl, "alt", false, AiSources.Own);
        _api.GetGate = new TaskCompletionSource();
        var viewModel = Create();
        var loading = viewModel.LoadAsync(Token);
        viewModel.BaseUrl = _baseUrl;
        viewModel.Model = "neu";

        await viewModel.SaveCommand.ExecuteAsync(null);
        _api.GetGate.SetResult();
        await loading;

        Assert.Equal("neu", viewModel.Model);
        Assert.Equal(Strings.AiSaved, viewModel.Message);
    }

    [Fact]
    public async Task SaveCommand_TokenSpeicherDefekt_ZeigtFehlerStattAbsturz()
    {
        var viewModel = new AiViewModel(new BrokenAiAccessService()) { BaseUrl = _baseUrl, Model = "vision-model" };

        await viewModel.SaveCommand.ExecuteAsync(null);

        Assert.True(viewModel.ShowError);
        Assert.Equal(Strings.AccountActionFailed, viewModel.Message);
        Assert.False(viewModel.IsBusy);
    }

    [Fact]
    public async Task Clear_VergisstAlles()
    {
        _api.Stored = new AccountAiResponse(_baseUrl, "vision-model", true, AiSources.Own);
        var viewModel = Create();
        await viewModel.LoadAsync(Token);

        viewModel.Clear();

        Assert.Equal(string.Empty, viewModel.BaseUrl);
        Assert.False(viewModel.HasKey);
        Assert.Equal(AiSource.None, viewModel.Source);
    }
}
