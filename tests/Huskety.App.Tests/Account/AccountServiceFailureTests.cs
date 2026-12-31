using Huskety.App.Application.Abstractions;
using Huskety.App.Application.Account;
using Huskety.App.Application.Sync;

namespace Huskety.App.Tests.Account;

public sealed class AccountServiceFailureTests
{
    private readonly FakeAccountApi _api = new();
    private readonly FakeSecretStore _secrets = new();
    private readonly FakeAccountSettings _settings = new();
    private readonly CancellationToken _ct = TestContext.Current.CancellationToken;

    private AccountService Create() =>
        new(_api, _settings, _secrets, new FakeHostResolver(), new FakeAppVersion("0.1.0"));

    private static SignInRequest Request() =>
        new("https://huskety.example.org", "anna", "geheimes-passwort", "Laptop", false);

    [Fact]
    public async Task SignOutAsync_EntfernenScheitert_VergisstLokalUndMeldetFehler()
    {
        var service = Create();
        await service.SignInAsync(Request(), _ct);
        _secrets.FailRemove = true;

        await Assert.ThrowsAsync<SecretStoreException>(() => service.SignOutAsync(_ct));

        Assert.Equal(AccountState.LocalOnly, service.State);
        Assert.Null(service.ServerAddress);
    }

    [Fact]
    public async Task SignOutAsync_LokalesLoeschenScheitert_GibtSperreFrei()
    {
        var service = Create();
        await service.SignInAsync(Request(), _ct);
        _settings.FailClear = true;

        await Assert.ThrowsAsync<IOException>(() => service.SignOutAsync(_ct));

        var next = ((ISyncCredentials)service).GetAsync(_ct);
        await next.WaitAsync(TimeSpan.FromSeconds(5), _ct);
    }

    [Fact]
    public async Task ListDevicesAsync_AbgelaufenUndEntfernenScheitert_MarktAbgelaufenUndMeldetFehler()
    {
        var service = Create();
        await service.SignInAsync(Request(), _ct);
        _secrets.FailRemove = true;
        _api.NextFailure = ApiFailure.Unauthorized;

        await Assert.ThrowsAsync<SecretStoreException>(() => service.ListDevicesAsync(_ct));

        Assert.Equal(AccountState.SessionExpired, service.State);
    }

    [Fact]
    public async Task SignInAsync_TokenSpeichernScheitert_HinterlaesstKeinKonto()
    {
        _secrets.FailStore = true;
        var service = Create();

        await Assert.ThrowsAsync<SecretStoreException>(() => service.SignInAsync(Request(), _ct));

        Assert.Null(_settings.ServerAddress);
        Assert.Equal(AccountState.LocalOnly, service.State);
    }

    [Fact]
    public async Task SignInAsync_MarkierungSchreibenScheitert_HinterlaesstWederKontoNochToken()
    {
        _settings.FailSetSessionExpired = true;
        var service = Create();

        await Assert.ThrowsAsync<IOException>(() => service.SignInAsync(Request(), _ct));

        Assert.Null(_settings.ServerAddress);
        Assert.Empty(_secrets.Values);
        Assert.Equal(AccountState.LocalOnly, service.State);
    }

    [Fact]
    public async Task InitializeAsync_TokenOhneServeradresse_IstLokalUndRaeumtDasTokenAuf()
    {
        _secrets.Values["session-token"] = "alt";
        var service = Create();

        await service.InitializeAsync(_ct);

        Assert.Equal(AccountState.LocalOnly, service.State);
        Assert.Empty(_secrets.Values);
    }

    [Fact]
    public async Task InitializeAsync_TokenMitServeradresse_IstAngemeldet()
    {
        _secrets.Values["session-token"] = "token";
        _settings.ServerAddress = "https://huskety.example.org";
        var service = Create();

        await service.InitializeAsync(_ct);

        Assert.Equal(AccountState.SignedIn, service.State);
    }

    [Fact]
    public async Task ListDevicesAsync_PasswortwechselOffen_MeldetPasswortwechsel()
    {
        var service = Create();
        await service.SignInAsync(Request(), _ct);
        _api.NextFailure = ApiFailure.PasswordChangeRequired;

        var list = await service.ListDevicesAsync(_ct);

        Assert.Equal(AccountActionResult.PasswordChangeRequired, list.Result);
        Assert.Equal(AccountState.SignedIn, service.State);
    }
}
