using Huskety.Contracts;
using Huskety.Domain.Ai;
using Huskety.Server.Application.Ai;

namespace Huskety.Server.Tests.Ai;

public sealed class AiProviderResolverTests
{
    private static readonly DateTimeOffset _now = new(2026, 12, 30, 9, 0, 0, TimeSpan.Zero);

    private readonly FakeAiSettingsStore _store = new();
    private readonly FakeOwnAiSettingsStore _own = new();
    private readonly FakeSecretProtector _protector = new();

    private AiProviderResolver Resolver => new(_store, _own, _protector);

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    public async Task ResolveAsync_OhneAnbieter_LiefertKeinen()
    {
        var provider = await Resolver.ResolveAsync(Guid.NewGuid(), Ct);

        Assert.Null(provider);
    }

    [Fact]
    public async Task ResolveAsync_AnbieterDesAdmins_LiefertIhnMitEntschluesseltemSchluessel()
    {
        var settings = AiSettings.Create("https://api.mistral.ai/v1", "mistral-small-latest", allowOwnProviders: true, _now);
        settings.ChangeKey(_protector.Protect("sk-test-schluessel"));
        _store.Stored = settings;

        var provider = await Resolver.ResolveAsync(Guid.NewGuid(), Ct);

        Assert.NotNull(provider);
        Assert.Equal((new Uri("https://api.mistral.ai/v1"), "mistral-small-latest", "sk-test-schluessel"),
            (provider.BaseUrl, provider.Model, provider.ApiKey));
        Assert.DoesNotContain("sk-test-schluessel", provider.ToString(), StringComparison.Ordinal);
    }

    [Fact]
    public async Task ResolveAsync_AnbieterOhneSchluessel_LiefertIhnOhneSchluessel()
    {
        _store.Stored = AiSettings.Create("http://ki.intern/v1", "llava", allowOwnProviders: false, _now);

        var provider = await Resolver.ResolveAsync(Guid.NewGuid(), Ct);

        Assert.NotNull(provider);
        Assert.Null(provider.ApiKey);
    }

    [Fact]
    public async Task ResolveAsync_SchluesselNichtEntschluesselbar_LiefertKeinen()
    {
        var settings = AiSettings.Create("https://api.mistral.ai/v1", "mistral-small-latest", allowOwnProviders: true, _now);
        settings.ChangeKey("mit-verlorenem-schluessel-verschluesselt");
        _store.Stored = settings;

        var provider = await Resolver.ResolveAsync(Guid.NewGuid(), Ct);

        Assert.Null(provider);
    }

    [Fact]
    public async Task ResolveAsync_EigenerUndAdminZugang_NimmtDenEigenen()
    {
        var user = Guid.NewGuid();
        _store.Stored = AiSettings.Create("https://api.mistral.ai/v1", "mistral-small-latest", allowOwnProviders: true, _now);
        _own.Stored[user] = Own(user, "sk-eigener-schluessel");

        var provider = await Resolver.ResolveAsync(user, Ct);

        Assert.NotNull(provider);
        Assert.Equal((new Uri("https://ki.example/v1"), "eigenes-modell", "sk-eigener-schluessel"),
            (provider.BaseUrl, provider.Model, provider.ApiKey));
    }

    [Fact]
    public async Task ResolveAsync_EigenerZugangOhneAdminEinstellungen_NimmtDenEigenen()
    {
        var user = Guid.NewGuid();
        _own.Stored[user] = Own(user, null);

        var provider = await Resolver.ResolveAsync(user, Ct);

        Assert.Equal("eigenes-modell", provider?.Model);
    }

    [Fact]
    public async Task ResolveAsync_EigeneZugaengeAbgeschaltet_IgnoriertDenEigenenUndNimmtDenDesAdmins()
    {
        var user = Guid.NewGuid();
        _store.Stored = AiSettings.Create("https://api.mistral.ai/v1", "mistral-small-latest", allowOwnProviders: false, _now);
        _own.Stored[user] = Own(user, "sk-eigener-schluessel");

        var provider = await Resolver.ResolveAsync(user, Ct);

        Assert.Equal("mistral-small-latest", provider?.Model);
        Assert.Null(provider?.ApiKey);
    }

    [Fact]
    public async Task ResolveAsync_EigenerZugangEinesAnderenKontos_NimmtDenDesAdmins()
    {
        var other = Guid.NewGuid();
        _store.Stored = AiSettings.Create("https://api.mistral.ai/v1", "mistral-small-latest", allowOwnProviders: true, _now);
        _own.Stored[other] = Own(other, "sk-fremder-schluessel");

        var provider = await Resolver.ResolveAsync(Guid.NewGuid(), Ct);

        Assert.Equal("mistral-small-latest", provider?.Model);
    }

    [Fact]
    public async Task ResolveAsync_EigenerSchluesselNichtEntschluesselbar_LiefertKeinenStattDenDesAdmins()
    {
        var user = Guid.NewGuid();
        _store.Stored = AiSettings.Create("https://api.mistral.ai/v1", "mistral-small-latest", allowOwnProviders: true, _now);
        var own = Own(user, null);
        own.ChangeKey("mit-verlorenem-schluessel-verschluesselt");
        _own.Stored[user] = own;

        var provider = await Resolver.ResolveAsync(user, Ct);

        Assert.Null(provider);
    }

    [Theory]
    [InlineData(AiCheckResult.Succeeded, null)]
    [InlineData(AiCheckResult.Unauthorized, ProblemTypes.AiUnauthorized)]
    [InlineData(AiCheckResult.KeyUnreadable, ProblemTypes.AiUnauthorized)]
    [InlineData(AiCheckResult.Unreachable, ProblemTypes.AiUnreachable)]
    [InlineData(AiCheckResult.Blocked, ProblemTypes.OutboundBlocked)]
    public void TypeOf_Ergebnis_LiefertProblemType(AiCheckResult result, string? expected) =>
        Assert.Equal(expected, AiProblems.TypeOf(result));

    private OwnAiSettings Own(Guid user, string? key)
    {
        var own = OwnAiSettings.Create(user, "https://ki.example/v1", "eigenes-modell", _now);
        own.ChangeKey(key is null ? null : _protector.Protect(key));
        return own;
    }
}
