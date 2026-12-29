using Huskety.App.Application.Abstractions;
using Huskety.App.Application.Ntfy;
using Huskety.App.Resources;
using Huskety.App.Tests.Sync;
using Huskety.App.ViewModels.Settings;
using Huskety.Contracts;

namespace Huskety.App.Tests.Ntfy;

public sealed class NtfyViewModelTests
{
    private readonly FakeSyncCredentials _credentials = new();
    private readonly FakeNtfyApi _api = new();

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    private NtfyViewModel Create() => new(new NtfyService(_credentials, _api));

    [Fact]
    public async Task LoadAsync_GespeicherteAnbindung_FuelltFormularOhneToken()
    {
        _api.Stored = new NtfySettingsResponse(null, "https://ntfy.example.org", "huskety", true, true, ProblemTypes.NtfyUnreachable);
        var viewModel = Create();

        await viewModel.LoadAsync(Token);

        Assert.Equal(string.Empty, viewModel.ServerUrl);
        Assert.Equal("huskety", viewModel.Topic);
        Assert.Equal(string.Empty, viewModel.Token);
        Assert.True(viewModel.HideTitle);
        Assert.True(viewModel.HasToken);
        Assert.True(viewModel.IsConfigured);
        Assert.Equal(Strings.NtfyTokenStored, viewModel.TokenHint);
        Assert.Equal(Strings.Format(nameof(Strings.NtfyServerDefault), "https://ntfy.example.org"), viewModel.ServerPlaceholder);
        Assert.Equal(Strings.Format(nameof(Strings.NtfyLastError), Strings.NtfyErrorUnreachable), viewModel.LastErrorText);
        Assert.True(viewModel.HasLastError);
        Assert.False(viewModel.ShowError);
    }

    [Fact]
    public async Task LoadAsync_OhneAnbindung_LeeresFormularOhneMeldung()
    {
        var viewModel = Create();

        await viewModel.LoadAsync(Token);

        Assert.False(viewModel.IsConfigured);
        Assert.Equal(Strings.NtfyServerPlaceholder, viewModel.ServerPlaceholder);
        Assert.Equal(Strings.NtfyTokenOptional, viewModel.TokenHint);
        Assert.False(viewModel.ShowError);
        Assert.False(viewModel.ShowSuccess);
    }

    [Fact]
    public async Task TestCommand_Erfolg_ZeigtErfolgUndLeertToken()
    {
        var viewModel = Create();
        viewModel.Topic = "huskety";
        viewModel.Token = "tk_geheim";

        await viewModel.TestCommand.ExecuteAsync(null);

        Assert.True(viewModel.ShowSuccess);
        Assert.Equal(Strings.NtfyTestSent, viewModel.Message);
        Assert.Equal(string.Empty, viewModel.Token);
        Assert.True(viewModel.HasToken);
        Assert.False(viewModel.HasLastError);
        Assert.False(viewModel.IsBusy);
    }

    [Theory]
    [InlineData(ApiFailure.NtfyUnauthorized, ProblemTypes.NtfyUnauthorized)]
    [InlineData(ApiFailure.NtfyUnreachable, ProblemTypes.NtfyUnreachable)]
    [InlineData(ApiFailure.OutboundBlocked, ProblemTypes.OutboundBlocked)]
    public async Task TestCommand_ProblemType_ZeigtFehlerUndLetztenFehler(ApiFailure failure, string type)
    {
        _api.TestFailure = failure;
        _api.ErrorAfterTest = type;
        var viewModel = Create();
        viewModel.Topic = "huskety";

        await viewModel.TestCommand.ExecuteAsync(null);

        var expected = NtfyTexts.MessageFor(NtfyService.ErrorOf(type)!.Value);
        Assert.True(viewModel.ShowError);
        Assert.Equal(expected, viewModel.Message);
        Assert.Equal(Strings.Format(nameof(Strings.NtfyLastError), expected), viewModel.LastErrorText);
    }

    [Fact]
    public async Task SaveCommand_UngueltigesTopic_ZeigtVerstaendlicheMeldung()
    {
        var viewModel = Create();
        viewModel.Topic = "kein topic";

        await viewModel.SaveCommand.ExecuteAsync(null);

        Assert.True(viewModel.ShowError);
        Assert.Equal(Strings.NtfyErrorTopic, viewModel.Message);
        Assert.Equal("kein topic", viewModel.Topic);
    }

    [Fact]
    public async Task RemoveTokenCommand_EntferntTokenUndBehaeltRest()
    {
        _api.Stored = new NtfySettingsResponse("https://ntfy.example.org", "https://ntfy.example.org", "huskety", true, false, null);
        var viewModel = Create();
        await viewModel.LoadAsync(Token);

        await viewModel.RemoveTokenCommand.ExecuteAsync(null);

        Assert.False(viewModel.HasToken);
        Assert.Equal("https://ntfy.example.org", viewModel.ServerUrl);
        Assert.Equal(Strings.NtfyTokenRemoved, viewModel.Message);
    }

    [Fact]
    public async Task DeleteCommand_LeertFormular()
    {
        _api.Stored = new NtfySettingsResponse(null, "https://ntfy.example.org", "huskety", true, false, ProblemTypes.NtfyUnreachable);
        var viewModel = Create();
        await viewModel.LoadAsync(Token);

        await viewModel.DeleteCommand.ExecuteAsync(null);

        Assert.False(viewModel.IsConfigured);
        Assert.Equal(string.Empty, viewModel.Topic);
        Assert.False(viewModel.HasLastError);
        Assert.Equal(Strings.NtfyDeleted, viewModel.Message);
    }

    [Fact]
    public async Task LoadAsync_EndetNachSpeichern_UeberschreibtGespeichertenStandNicht()
    {
        _api.Stored = new NtfySettingsResponse(null, "https://ntfy.example.org", "alt", false, false, null);
        _api.GetGate = new TaskCompletionSource();
        var viewModel = Create();
        var loading = viewModel.LoadAsync(Token);
        viewModel.Topic = "neu";

        await viewModel.SaveCommand.ExecuteAsync(null);
        _api.GetGate.SetResult();
        await loading;

        Assert.Equal("neu", viewModel.Topic);
        Assert.Equal(Strings.NtfySaved, viewModel.Message);
    }

    [Fact]
    public async Task SaveCommand_TokenSpeicherDefekt_ZeigtFehlerStattAbsturz()
    {
        var viewModel = new NtfyViewModel(new BrokenNtfyService()) { Topic = "huskety" };

        await viewModel.SaveCommand.ExecuteAsync(null);

        Assert.True(viewModel.ShowError);
        Assert.Equal(Strings.AccountActionFailed, viewModel.Message);
        Assert.False(viewModel.IsBusy);
    }

    [Fact]
    public void MessageFor_JederFehler_HatEigeneMeldung()
    {
        var failures = Enum.GetValues<NtfyStatus>().Where(status => status != NtfyStatus.Success).ToList();

        var messages = failures.Select(NtfyTexts.MessageFor).ToList();

        Assert.Equal(failures.Count, messages.Distinct().Count());
        Assert.All(messages, message => Assert.False(string.IsNullOrWhiteSpace(message)));
    }
}
