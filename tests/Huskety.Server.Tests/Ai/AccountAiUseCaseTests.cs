using Huskety.Contracts;
using Huskety.Domain.Ai;
using Huskety.Server.Application.Ai;
using Huskety.Server.Application.Todos;

namespace Huskety.Server.Tests.Ai;

public sealed class AccountAiUseCaseTests
{
    private const string _key = "sk-test-eigener-schluessel";

    private static readonly DateTimeOffset _now = new(2026, 12, 30, 9, 0, 0, TimeSpan.Zero);

    private readonly Guid _user = Guid.NewGuid();
    private readonly FakeAiSettingsStore _admin = new();
    private readonly FakeOwnAiSettingsStore _own = new();
    private readonly FakeSecretProtector _protector = new();
    private readonly FakeAiClient _client = new();

    private AccountAiUseCase UseCase => new(_admin, _own, _protector, _client, new FixedTimeProvider());

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    private static AccountAiRequest Request(string? apiKey = null, string? model = "eigenes-modell") =>
        new("https://ki.example/v1/", model, apiKey);

    private void AdminProvider(bool allowOwn) =>
        _admin.Stored = AiSettings.Create("https://api.mistral.ai/v1", "mistral-small-latest", allowOwn, _now);

    [Fact]
    public async Task GetAsync_OhneZugaenge_LiefertQuelleNone()
    {
        var response = await UseCase.GetAsync(_user, Ct);

        Assert.Equal(new AccountAiResponse(null, null, HasKey: false, AiSources.None), response);
    }

    [Fact]
    public async Task GetAsync_NurAdminZugang_LiefertQuelleAdmin()
    {
        AdminProvider(allowOwn: true);

        Assert.Equal(AiSources.Admin, (await UseCase.GetAsync(_user, Ct)).Source);
    }

    [Fact]
    public async Task PutAsync_MitSchluessel_SpeichertNurVerschluesseltUndQuelleOwn()
    {
        AdminProvider(allowOwn: true);

        var result = await UseCase.PutAsync(_user, Request(_key), Ct);

        Assert.Equal(new AccountAiResponse("https://ki.example/v1", "eigenes-modell", HasKey: true, AiSources.Own), result.Saved?.Value);
        Assert.Equal(_key, _protector.Unprotect(_own.Stored[_user].ProtectedKey!));
        Assert.NotEqual(_key, _own.Stored[_user].ProtectedKey);
    }

    [Fact]
    public async Task PutAsync_OhneSchluessel_BehaeltIhnUndLeererSchluesselEntferntIhn()
    {
        await UseCase.PutAsync(_user, Request(_key), Ct);

        var kept = await UseCase.PutAsync(_user, Request(model: "anderes-modell"), Ct);
        var removed = await UseCase.PutAsync(_user, Request(apiKey: ""), Ct);

        Assert.True(kept.Saved?.Value?.HasKey);
        Assert.Equal("anderes-modell", kept.Saved?.Value?.Model);
        Assert.False(removed.Saved?.Value?.HasKey);
    }

    [Fact]
    public async Task PutAsync_EigeneZugaengeAbgeschaltet_LehntAbUndSpeichertNichts()
    {
        AdminProvider(allowOwn: false);

        var result = await UseCase.PutAsync(_user, Request(_key), Ct);

        Assert.True(result.OwnDisabled);
        Assert.Null(result.Saved);
        Assert.Empty(_own.Stored);
    }

    [Theory]
    [InlineData("ki.example/v1", "modell", null, "baseUrl")]
    [InlineData("https://nutzer:pw@ki.example/v1", "modell", null, "baseUrl")]
    [InlineData("https://ki.example/v1", "", null, "model")]
    [InlineData("https://ki.example/v1", "mit leerzeichen", null, "model")]
    [InlineData("https://ki.example/v1", "modell", "mit leerzeichen", "apiKey")]
    public async Task PutAsync_Ungueltig_LiefertFehlerJeFeld(string baseUrl, string model, string? apiKey, string field)
    {
        var result = await UseCase.PutAsync(_user, new AccountAiRequest(baseUrl, model, apiKey), Ct);

        Assert.Equal(TodoOutcome.Invalid, result.Saved?.Outcome);
        Assert.Contains(field, result.Saved!.Errors!.Keys);
        Assert.Empty(_own.Stored);
    }

    [Fact]
    public async Task DeleteAsync_EigeneZugaengeAbgeschaltet_EntferntDenEigenenTrotzdem()
    {
        await UseCase.PutAsync(_user, Request(_key), Ct);
        AdminProvider(allowOwn: false);

        var first = await UseCase.DeleteAsync(_user, Ct);
        var second = await UseCase.DeleteAsync(_user, Ct);

        Assert.Equal((TodoOutcome.Ok, TodoOutcome.NotFound), (first, second));
    }

    [Fact]
    public async Task TestAsync_EigenerZugang_PrueftDenEigenenMitSchluessel()
    {
        AdminProvider(allowOwn: true);
        await UseCase.PutAsync(_user, Request(_key), Ct);

        var result = await UseCase.TestAsync(_user, Ct);

        Assert.Equal(AiCheckResult.Succeeded, result);
        Assert.Equal((new Uri("https://ki.example/v1"), _key), Assert.Single(_client.Calls));
    }

    [Fact]
    public async Task TestAsync_EigeneZugaengeAbgeschaltet_PrueftDenDesAdmins()
    {
        await UseCase.PutAsync(_user, Request(_key), Ct);
        AdminProvider(allowOwn: false);

        await UseCase.TestAsync(_user, Ct);

        Assert.Equal((new Uri("https://api.mistral.ai/v1"), null), Assert.Single(_client.Calls));
        Assert.Equal(AiSources.Admin, (await UseCase.GetAsync(_user, Ct)).Source);
    }

    [Fact]
    public async Task TestAsync_KeinZugang_LiefertNullOhneAufruf()
    {
        Assert.Null(await UseCase.TestAsync(_user, Ct));
        Assert.Empty(_client.Calls);
    }
}
