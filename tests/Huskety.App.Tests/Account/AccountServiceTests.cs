using Huskety.App.Application.Abstractions;
using Huskety.App.Application.Account;

namespace Huskety.App.Tests.Account;

public sealed class AccountServiceTests
{
    private const string _address = "https://huskety.example.org";

    private readonly FakeAccountApi _api = new();
    private readonly FakeSecretStore _secrets = new();
    private readonly FakeAccountSettings _settings = new();
    private readonly CancellationToken _ct = TestContext.Current.CancellationToken;

    private AccountService Create(string appVersion = "0.1.0", params string[] resolved) =>
        new(_api, _settings, _secrets, new FakeHostResolver(resolved), new FakeAppVersion(appVersion));

    private static SignInRequest Request(string address = _address, bool confirmed = false) =>
        new(address, "anna", "geheimes-passwort", "Laptop", confirmed);

    [Fact]
    public async Task SignInAsync_RichtigeDaten_SpeichertTokenNurImSecretStore()
    {
        var service = Create();

        var result = await service.SignInAsync(Request(), _ct);

        Assert.Equal(SignInResult.Success, result);
        Assert.Equal("token-1", _secrets.Values["session-token"]);
        Assert.Equal(AccountState.SignedIn, service.State);
        Assert.Equal("Laptop", _api.LastDeviceName);
        Assert.Equal("anna", _settings.UserName);
    }

    [Fact]
    public async Task SignInAsync_FalschesPasswort_MeldetNichtAnUndSpeichertNichts()
    {
        _api.LoginFailure = ApiFailure.InvalidCredentials;
        var service = Create();

        var result = await service.SignInAsync(Request(), _ct);

        Assert.Equal(SignInResult.InvalidCredentials, result);
        Assert.Empty(_secrets.Values);
        Assert.Equal(AccountState.LocalOnly, service.State);
    }

    [Fact]
    public async Task SignInAsync_GesperrtesKonto_MeldetSperre()
    {
        _api.LoginFailure = ApiFailure.Locked;

        Assert.Equal(SignInResult.Locked, await Create().SignInAsync(Request(), _ct));
    }

    [Fact]
    public async Task SignInAsync_AppZuAlt_GleichtNichtAb()
    {
        _api.MinAppVersion = "2.0.0";
        var service = Create(appVersion: "1.9.9-beta");

        var result = await service.SignInAsync(Request(), _ct);

        Assert.Equal(SignInResult.AppTooOld, result);
        Assert.Empty(_secrets.Values);
    }

    [Fact]
    public async Task SignInAsync_EinmalPasswort_MeldetPasswortwechselAn()
    {
        _api.MustChangePassword = true;

        Assert.Equal(SignInResult.PasswordChangeRequired, await Create().SignInAsync(Request(), _ct));
    }

    [Fact]
    public async Task SignInAsync_HttpAnPrivateAdresse_VerlangtErstBestaetigung()
    {
        var service = Create("0.1.0", "192.168.1.20");

        var first = await service.SignInAsync(Request("http://nas.local:8080"), _ct);
        var second = await service.SignInAsync(Request("http://nas.local:8080", confirmed: true), _ct);

        Assert.Equal(SignInResult.NeedsConfirmation, first);
        Assert.Equal(SignInResult.Success, second);
    }

    [Fact]
    public async Task SignInAsync_HttpAnOeffentlicheAdresse_WirdAbgewiesenAuchMitBestaetigung()
    {
        var service = Create("0.1.0", "93.184.216.34");

        var result = await service.SignInAsync(Request("http://example.org", confirmed: true), _ct);

        Assert.Equal(SignInResult.InsecureAddress, result);
    }

    [Fact]
    public async Task ListDevicesAsync_AbgelaufenesToken_BehaeltNameUndMeldetAblauf()
    {
        var service = Create();
        await service.SignInAsync(Request(), _ct);
        _api.NextFailure = ApiFailure.Unauthorized;

        var list = await service.ListDevicesAsync(_ct);

        Assert.Equal(AccountActionResult.SessionExpired, list.Result);
        Assert.Equal(AccountState.SessionExpired, service.State);
        Assert.Empty(_secrets.Values);
        Assert.Equal("anna", service.UserName);
    }

    [Fact]
    public async Task ListDevicesAsync_ServerNichtErreichbar_BleibtAngemeldet()
    {
        var service = Create();
        await service.SignInAsync(Request(), _ct);
        _api.NextFailure = ApiFailure.Network;

        var list = await service.ListDevicesAsync(_ct);

        Assert.Equal(AccountActionResult.Offline, list.Result);
        Assert.Equal(AccountState.SignedIn, service.State);
    }

    [Fact]
    public async Task EndDeviceAsync_AnderesGeraet_MeldetNurDiesesAb()
    {
        var service = Create();
        await service.SignInAsync(Request(), _ct);
        var other = new DeviceDto(Guid.NewGuid(), "Handy", DateTimeOffset.UtcNow, false);

        var result = await service.EndDeviceAsync(other, _ct);

        Assert.Equal(AccountActionResult.Success, result);
        Assert.Equal([other.Id], _api.EndedSessions);
        Assert.Equal(AccountState.SignedIn, service.State);
    }

    [Fact]
    public async Task SignOutAsync_AngemeldetesGeraet_EntferntTokenUndMeldetAmServerAb()
    {
        var service = Create();
        await service.SignInAsync(Request(), _ct);

        await service.SignOutAsync(_ct);

        Assert.Equal(1, _api.Logouts);
        Assert.Empty(_secrets.Values);
        Assert.Equal(AccountState.LocalOnly, service.State);
    }

    [Fact]
    public async Task SignOutAsync_OhneVerbindung_EntferntTokenNurLokal()
    {
        var service = Create();
        await service.SignInAsync(Request(), _ct);
        _api.LogoutFailure = ApiFailure.Network;

        await service.SignOutAsync(_ct);

        Assert.Equal(1, _api.Logouts);
        Assert.Empty(_secrets.Values);
        Assert.Null(_settings.ServerAddress);
        Assert.Equal(AccountState.LocalOnly, service.State);
    }

    [Fact]
    public async Task SignOutAsync_AbbruchBeimWiderruf_VergisstKontoTrotzdem()
    {
        var service = Create();
        await service.SignInAsync(Request(), _ct);
        _api.LogoutCanceled = true;

        await Assert.ThrowsAsync<OperationCanceledException>(() => service.SignOutAsync(_ct));

        Assert.Empty(_secrets.Values);
        Assert.Equal(AccountState.LocalOnly, service.State);
    }
}
