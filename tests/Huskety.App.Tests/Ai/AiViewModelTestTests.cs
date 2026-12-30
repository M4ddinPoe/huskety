using Huskety.App.Application.Abstractions;
using Huskety.App.Application.Ai;
using Huskety.App.Resources;
using Huskety.App.Tests.Sync;
using Huskety.App.ViewModels.Settings;
using Huskety.Contracts;

namespace Huskety.App.Tests.Ai;

/// <summary>"Verbindung testen": Erfolg und eine verstaendliche Meldung fuer jeden Problem-Type.</summary>
public sealed class AiViewModelTestTests
{
    private const string _baseUrl = "https://ai.example.org/v1";

    private readonly FakeSyncCredentials _credentials = new();
    private readonly FakeAiApi _api = new();

    private AiViewModel Create() => new(new AiAccessService(_credentials, _api));

    [Fact]
    public async Task TestCommand_MitEingaben_SpeichertZuerstUndZeigtErfolg()
    {
        var viewModel = Create();
        viewModel.BaseUrl = _baseUrl;
        viewModel.Model = "vision-model";
        viewModel.ApiKey = "sk-test";

        await viewModel.TestCommand.ExecuteAsync(null);

        Assert.Equal(["put", "test"], _api.Calls);
        Assert.True(viewModel.ShowSuccess);
        Assert.Equal(Strings.AiTestSucceeded, viewModel.Message);
        Assert.Equal(string.Empty, viewModel.ApiKey);
        Assert.Equal(AiSource.Own, viewModel.Source);
    }

    [Fact]
    public async Task TestCommand_OhneEingaben_PrueftZugangDesAdminsOhneSpeichern()
    {
        _api.AdminConfigured = true;
        var viewModel = Create();

        await viewModel.TestCommand.ExecuteAsync(null);

        Assert.Equal(["test"], _api.Calls);
        Assert.True(viewModel.ShowSuccess);
        Assert.Equal(Strings.AiTestSucceeded, viewModel.Message);
    }

    [Fact]
    public async Task TestCommand_KeinZugang_ZeigtNichtEingerichtet()
    {
        var viewModel = Create();

        await viewModel.TestCommand.ExecuteAsync(null);

        Assert.True(viewModel.ShowError);
        Assert.Equal(Strings.AiErrorNotConfigured, viewModel.Message);
    }

    [Theory]
    [InlineData(ApiFailure.OutboundBlocked, AiStatus.Blocked)]
    [InlineData(ApiFailure.AiUnauthorized, AiStatus.Unauthorized)]
    [InlineData(ApiFailure.AiUnreachable, AiStatus.Unreachable)]
    [InlineData(ApiFailure.Network, AiStatus.Offline)]
    [InlineData(ApiFailure.Unauthorized, AiStatus.SessionExpired)]
    [InlineData(ApiFailure.Other, AiStatus.Failed)]
    public async Task TestCommand_ProblemType_ZeigtPassendeMeldung(ApiFailure failure, AiStatus expected)
    {
        _api.AdminConfigured = true;
        _api.TestFailure = failure;
        var viewModel = Create();

        await viewModel.TestCommand.ExecuteAsync(null);

        Assert.True(viewModel.ShowError);
        Assert.Equal(AiTexts.MessageFor(expected), viewModel.Message);
        Assert.Equal(failure == ApiFailure.Unauthorized, _credentials.Expired);
    }

    [Fact]
    public async Task TestCommand_EigeneZugaengeAbgeschaltet_ZeigtOwnAiDisabledOhneTest()
    {
        _api.Stored = new AccountAiResponse(_baseUrl, "vision-model", false, AiSources.Admin);
        _api.PutFailure = ApiFailure.OwnAiDisabled;
        var viewModel = Create();
        viewModel.BaseUrl = _baseUrl;
        viewModel.Model = "vision-model";

        await viewModel.TestCommand.ExecuteAsync(null);

        Assert.DoesNotContain("test", _api.Calls);
        Assert.True(viewModel.ShowError);
        Assert.Equal(Strings.AiErrorOwnDisabled, viewModel.Message);
    }

    [Fact]
    public async Task TestCommand_OhneKonto_ZeigtOffline()
    {
        _credentials.Available = false;
        var viewModel = Create();

        await viewModel.TestCommand.ExecuteAsync(null);

        Assert.Empty(_api.Calls);
        Assert.Equal(Strings.AccountOffline, viewModel.Message);
    }

    [Fact]
    public void MessageFor_JederFehler_HatEigeneMeldung()
    {
        var failures = Enum.GetValues<AiStatus>().Where(status => status != AiStatus.Success).ToList();

        var messages = failures.Select(AiTexts.MessageFor).ToList();

        Assert.Equal(failures.Count, messages.Distinct().Count());
        Assert.All(messages, message => Assert.False(string.IsNullOrWhiteSpace(message)));
    }

    [Fact]
    public void SourceText_JedeQuelle_HatEigenenText()
    {
        var texts = Enum.GetValues<AiSource>().Select(AiTexts.SourceText).ToList();

        Assert.Equal(texts.Count, texts.Distinct().Count());
    }
}
