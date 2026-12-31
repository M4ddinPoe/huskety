using Huskety.App.Application.Abstractions;
using Huskety.App.Application.Account;
using Huskety.App.Application.Sync;

namespace Huskety.App.Tests.Account;

/// <summary>Eine spaete Antwort oder Abmeldung der alten Sitzung darf eine inzwischen neue Anmeldung nie beruehren.</summary>
public sealed class AccountServiceSessionTests
{
    private readonly FakeAccountApi _api = new();
    private readonly FakeSecretStore _secrets = new();
    private readonly FakeAccountSettings _settings = new();
    private readonly CancellationToken _ct = TestContext.Current.CancellationToken;

    private AccountService Create() =>
        new(_api, _settings, _secrets, new FakeHostResolver(), new FakeAppVersion("0.1.0"));

    private static SignInRequest Request() =>
        new("https://huskety.example.org", "anna", "geheimes-passwort", "Laptop", false);

    /// <summary>Stellt eine Anmeldung nach: anderes Konto oder derselbe Nutzer mit neuem Token.</summary>
    private void SignInElsewhere(string userName, string token)
    {
        _settings.SaveAccount("https://huskety.example.org", userName);
        _secrets.Values[_secrets.Values.Keys.Single()] = token;
        _settings.SetSessionExpired(false);
    }

    [Theory]
    [InlineData("ben", "token-2")]
    [InlineData("anna", "token-2")]
    public async Task ListDevicesAsync_NeueAnmeldungWaehrendDerAbfrage_401SperrtDieNeueAnmeldungNicht(string userName, string token)
    {
        var service = Create();
        await service.SignInAsync(Request(), _ct);
        _api.NextFailure = ApiFailure.Unauthorized;
        _api.OnRequest = () => SignInElsewhere(userName, token);

        var list = await service.ListDevicesAsync(_ct);

        Assert.Equal(AccountActionResult.Failed, list.Result);
        Assert.Empty(list.Devices);
        Assert.Equal(AccountState.SignedIn, service.State);
        Assert.Contains(token, _secrets.Values.Values);
    }

    [Fact]
    public async Task ListDevicesAsync_401OhneNeueAnmeldung_SperrtDieSitzung()
    {
        var service = Create();
        await service.SignInAsync(Request(), _ct);
        _api.NextFailure = ApiFailure.Unauthorized;

        await service.ListDevicesAsync(_ct);

        Assert.Equal(AccountState.SessionExpired, service.State);
        Assert.Empty(_secrets.Values);
    }

    [Theory]
    [InlineData("ben", "token-2")]
    [InlineData("anna", "token-2")]
    public async Task SignOutAsync_NeueAnmeldungWaehrendDerAbmeldung_BehaeltDieNeueAnmeldung(string userName, string token)
    {
        var service = Create();
        await service.SignInAsync(Request(), _ct);
        _api.OnRequest = () => SignInElsewhere(userName, token);

        await service.SignOutAsync(_ct);

        Assert.Equal(AccountState.SignedIn, service.State);
        Assert.Equal(userName, _settings.UserName);
        Assert.Contains(token, _secrets.Values.Values);
    }

    [Fact]
    public async Task ListDevicesAsync_AndereAnmeldungWaehrendErfolgreicherAntwort_LiefertKeineGeraete()
    {
        var service = Create();
        await service.SignInAsync(Request(), _ct);
        _api.OnRequest = () => SignInElsewhere("ben", "token-2");

        var list = await service.ListDevicesAsync(_ct);

        Assert.Equal(AccountActionResult.Failed, list.Result);
        Assert.Empty(list.Devices);
        Assert.Equal(AccountState.SignedIn, service.State);
    }

    [Fact]
    public async Task SignOutAsync_SitzungWaehrendDerAbmeldungGesperrt_VergisstDasKonto()
    {
        var service = Create();
        await service.SignInAsync(Request(), _ct);
        _api.OnRequest = () =>
        {
            _secrets.Values.Clear();
            _settings.SetSessionExpired(true);
        };

        await service.SignOutAsync(_ct);

        Assert.Equal(AccountState.LocalOnly, service.State);
        Assert.Null(_settings.ServerAddress);
        Assert.False(_settings.SessionExpired);
    }

    [Fact]
    public async Task SignOutAsync_OhneNeueAnmeldung_VergisstDasKonto()
    {
        var service = Create();
        await service.SignInAsync(Request(), _ct);

        await service.SignOutAsync(_ct);

        Assert.Equal(AccountState.LocalOnly, service.State);
        Assert.Empty(_secrets.Values);
    }

    [Fact]
    public async Task ExpireAsync_AltesTokenDesselbenNutzers_SperrtNicht()
    {
        var service = Create();
        await service.SignInAsync(Request(), _ct);
        var credentials = (ISyncCredentials)service;
        var old = await credentials.GetAsync(_ct);
        SignInElsewhere("anna", "token-2");

        var expired = await credentials.ExpireAsync(old!, _ct);

        Assert.False(expired);
        Assert.Equal(AccountState.SignedIn, service.State);
    }

    [Fact]
    public async Task ExpireAsync_SitzungBereitsAbgelaufen_MeldetGesperrt()
    {
        var service = Create();
        await service.SignInAsync(Request(), _ct);
        var credentials = (ISyncCredentials)service;
        var used = await credentials.GetAsync(_ct);
        await credentials.ExpireAsync(used!, _ct);

        var expired = await credentials.ExpireAsync(used!, _ct);

        Assert.True(expired);
        Assert.Equal(AccountState.SessionExpired, service.State);
    }
}
