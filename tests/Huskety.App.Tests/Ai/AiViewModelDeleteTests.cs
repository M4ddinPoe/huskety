using Huskety.App.Application.Abstractions;
using Huskety.App.Application.Ai;
using Huskety.App.Resources;
using Huskety.App.Tests.Sync;
using Huskety.App.ViewModels.Settings;
using Huskety.Contracts;

namespace Huskety.App.Tests.Ai;

/// <summary>"Entfernen": der eigene Zugang verschwindet, danach gilt der Zugang des Admins oder keiner.</summary>
public sealed class AiViewModelDeleteTests
{
    private const string _baseUrl = "https://ai.example.org/v1";

    private readonly FakeSyncCredentials _credentials = new();
    private readonly FakeAiApi _api = new();

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    private AiViewModel Create() => new(new AiAccessService(_credentials, _api));

    [Fact]
    public async Task DeleteCommand_EntferntEigenenZugangUndZeigtGeltendenZugang()
    {
        _api.Stored = new AccountAiResponse(_baseUrl, "vision-model", true, AiSources.Own);
        _api.AdminConfigured = true;
        var viewModel = Create();
        await viewModel.LoadAsync(Token);

        await viewModel.DeleteCommand.ExecuteAsync(null);

        Assert.Null(_api.Stored);
        Assert.False(viewModel.HasOwn);
        Assert.False(viewModel.HasKey);
        Assert.Equal(string.Empty, viewModel.BaseUrl);
        Assert.Equal(AiSource.Admin, viewModel.Source);
        Assert.True(viewModel.ShowSuccess);
        Assert.Equal(Strings.AiDeleted, viewModel.Message);
    }

    [Fact]
    public async Task DeleteCommand_SchonEntfernt_GiltAlsErfolg()
    {
        var viewModel = Create();

        await viewModel.DeleteCommand.ExecuteAsync(null);

        Assert.True(viewModel.ShowSuccess);
        Assert.Equal(AiSource.None, viewModel.Source);
    }

    [Fact]
    public async Task DeleteCommand_Fehler_BehaeltFormular()
    {
        _api.Stored = new AccountAiResponse(_baseUrl, "vision-model", true, AiSources.Own);
        var viewModel = Create();
        await viewModel.LoadAsync(Token);
        _api.DeleteFailure = ApiFailure.Network;

        await viewModel.DeleteCommand.ExecuteAsync(null);

        Assert.True(viewModel.ShowError);
        Assert.Equal(Strings.AccountOffline, viewModel.Message);
        Assert.True(viewModel.HasOwn);
    }
}
