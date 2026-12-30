using Huskety.Server.Application.Ai;
using Huskety.Server.Infrastructure.Ai;

namespace Huskety.Server.Tests.Ai;

public sealed class AiAdminUseCaseTests
{
    private const string _key = "sk-test-schluessel";

    private readonly FakeAiSettingsStore _store = new();
    private readonly FakeSecretProtector _protector = new();
    private readonly FakeAiClient _client = new();

    private AiAdminUseCase UseCase => new(_store, _protector, _client, new FixedTimeProvider());

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    private static AiAdminInput Input(string? baseUrl = "https://api.mistral.ai/v1", string? model = "mistral-small-latest") =>
        new(baseUrl, model, AllowOwnProviders: true);

    [Fact]
    public async Task GetAsync_OhneAnbieter_LiefertVorgaben()
    {
        var view = await UseCase.GetAsync(Ct);

        Assert.Equal(new AiAdminView("https://api.mistral.ai/v1", null, HasKey: false, AllowOwnProviders: true), view);
    }

    [Fact]
    public async Task SaveAsync_MitSchluessel_SpeichertNurVerschluesselt()
    {
        var outcome = await UseCase.SaveAsync(Input("https://api.mistral.ai/v1/"), _key, Ct);

        Assert.Equal(AiSaveOutcome.Saved, outcome);
        Assert.Equal("https://api.mistral.ai/v1", _store.Stored!.BaseUrl);
        Assert.NotEqual(_key, _store.Stored.ProtectedKey);
        Assert.Equal(_key, _protector.Unprotect(_store.Stored.ProtectedKey!));
        Assert.True((await UseCase.GetAsync(Ct)).HasKey);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public async Task SaveAsync_LeererSchluessel_BehaeltGespeichertenSchluessel(string? newKey)
    {
        await UseCase.SaveAsync(Input(), _key, Ct);

        await UseCase.SaveAsync(Input(model: "pixtral-large-latest"), newKey, Ct);

        Assert.Equal("pixtral-large-latest", _store.Stored!.Model);
        Assert.Equal(_key, _protector.Unprotect(_store.Stored.ProtectedKey!));
    }

    [Fact]
    public async Task RemoveKeyAsync_GespeicherterSchluessel_IstDanachWeg()
    {
        await UseCase.SaveAsync(Input(), _key, Ct);

        await UseCase.RemoveKeyAsync(Ct);

        Assert.False((await UseCase.GetAsync(Ct)).HasKey);
    }

    [Theory]
    [InlineData("ftp://api.mistral.ai", "m", AiSaveOutcome.InvalidBaseUrl)]
    [InlineData("", "m", AiSaveOutcome.InvalidBaseUrl)]
    [InlineData(null, "m", AiSaveOutcome.InvalidBaseUrl)]
    [InlineData("https://api.mistral.ai/v1", "", AiSaveOutcome.InvalidModel)]
    [InlineData("https://api.mistral.ai/v1", null, AiSaveOutcome.InvalidModel)]
    public async Task SaveAsync_UngueltigeEingabe_SpeichertNichts(string? baseUrl, string? model, AiSaveOutcome expected)
    {
        var outcome = await UseCase.SaveAsync(Input(baseUrl, model), _key, Ct);

        Assert.Equal(expected, outcome);
        Assert.Null(_store.Stored);
    }

    [Fact]
    public async Task SaveAsync_SchluesselMitLeerzeichen_SpeichertNichts()
    {
        var outcome = await UseCase.SaveAsync(Input(), "sk mit leerzeichen", Ct);

        Assert.Equal(AiSaveOutcome.InvalidKey, outcome);
        Assert.Null(_store.Stored);
    }

    [Fact]
    public async Task TestAsync_GespeicherterAnbieter_RuftIhnMitSchluesselAuf()
    {
        await UseCase.SaveAsync(Input(), _key, Ct);
        _client.Result = AiCheckResult.Unauthorized;

        var result = await UseCase.TestAsync(Ct);

        Assert.Equal(AiCheckResult.Unauthorized, result);
        Assert.Equal((new Uri("https://api.mistral.ai/v1"), _key), Assert.Single(_client.Calls));
    }

    [Fact]
    public async Task TestAsync_SchluesselNichtEntschluesselbar_RuftNichtsAuf()
    {
        await UseCase.SaveAsync(Input(), _key, Ct);
        _store.Stored!.ChangeKey("mit-verlorenem-schluessel-verschluesselt");

        var result = await UseCase.TestAsync(Ct);

        Assert.Equal(AiCheckResult.KeyUnreadable, result);
        Assert.Empty(_client.Calls);
    }

    [Theory]
    [InlineData("https://api.mistral.ai/v1", "https://api.mistral.ai/v1/models")]
    [InlineData("https://api.mistral.ai/v1/", "https://api.mistral.ai/v1/models")]
    [InlineData("http://127.0.0.1:8080", "http://127.0.0.1:8080/models")]
    public void ModelsUrl_BasisUrl_HaengtModelsAn(string baseUrl, string expected) =>
        Assert.Equal(new Uri(expected), AiClient.ModelsUrl(new Uri(baseUrl)));
}
