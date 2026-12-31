using Huskety.App.Application.Abstractions;
using Huskety.App.Application.Ntfy;
using Huskety.App.Tests.Sync;
using Huskety.Contracts;

namespace Huskety.App.Tests.Ntfy;

public sealed class NtfyServiceTests
{
    private readonly FakeSyncCredentials _credentials = new();
    private readonly FakeNtfyApi _api = new();
    private readonly NtfyService _service;

    public NtfyServiceTests() => _service = new NtfyService(_credentials, _api);

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    private static NtfyInput Input(string server = "", string topic = "huskety_anna", string token = "") =>
        new(server, topic, token, HideTitle: true);

    [Fact]
    public async Task LoadAsync_OhneAnbindung_IstNichtEingerichtet()
    {
        var result = await _service.LoadAsync(Token);

        Assert.Equal(NtfyStatus.NotConfigured, result.Status);
        Assert.Null(result.Settings);
    }

    [Fact]
    public async Task LoadAsync_UnauthorizedNachAnmeldungEinerNeuenSitzung_MeldetNichtAbgelaufen()
    {
        _api.GetFailure = ApiFailure.Unauthorized;
        _api.GetGate = new TaskCompletionSource();

        var loading = _service.LoadAsync(Token);
        _credentials.SignInAs("server|ben", "token-ben");
        _api.GetGate.SetResult();
        var result = await loading;

        Assert.NotEqual(NtfyStatus.SessionExpired, result.Status);
        Assert.False(_credentials.Expired);
    }

    [Fact]
    public async Task LoadAsync_MitLetztemFehler_UebersetztProblemType()
    {
        _api.Stored = new NtfySettingsResponse(null, "https://ntfy.example.org", "huskety", true, false, ProblemTypes.NtfyUnauthorized);

        var result = await _service.LoadAsync(Token);

        Assert.Equal(NtfyStatus.Success, result.Status);
        Assert.Equal(NtfyStatus.Unauthorized, result.Settings!.LastError);
        Assert.Equal(string.Empty, result.Settings.ServerUrl);
        Assert.True(result.Settings.HasToken);
    }

    [Theory]
    [InlineData(null, null)]
    [InlineData(ProblemTypes.NtfyUnauthorized, NtfyStatus.Unauthorized)]
    [InlineData(ProblemTypes.NtfyUnreachable, NtfyStatus.Unreachable)]
    [InlineData(ProblemTypes.OutboundBlocked, NtfyStatus.Blocked)]
    [InlineData("https://huskety.app/problems/neu", NtfyStatus.Failed)]
    public void ErrorOf_ProblemType_WirdAbgebildet(string? type, NtfyStatus? expected) =>
        Assert.Equal(expected, NtfyService.ErrorOf(type));

    [Fact]
    public async Task LoadAsync_OhneKonto_IstOfflineOhneAufruf()
    {
        _credentials.Available = false;

        Assert.Equal(NtfyStatus.Offline, (await _service.LoadAsync(Token)).Status);
        Assert.Empty(_api.Calls);
    }

    [Fact]
    public async Task SaveAsync_LeereAdresseUndLeeresToken_SendetNullFuerStandardUndBehalten()
    {
        var result = await _service.SaveAsync(Input(server: "  ", topic: " huskety "), Token);

        Assert.Equal(NtfyStatus.Success, result.Status);
        var request = Assert.Single(_api.Puts);
        Assert.Null(request.ServerUrl);
        Assert.Equal("huskety", request.Topic);
        Assert.Null(request.Token);
        Assert.True(request.HideTitle);
    }

    [Fact]
    public async Task SaveAsync_TokenEntfernen_SendetLeereZeichenkette()
    {
        await _service.SaveAsync(Input(token: "tk_neu") with { RemoveToken = true }, Token);

        Assert.Equal(string.Empty, Assert.Single(_api.Puts).Token);
    }

    [Theory]
    [InlineData("ftp://ntfy.example.org", "huskety", "", NtfyStatus.InvalidServerUrl)]
    [InlineData("https://nutzer:pw@ntfy.example.org", "huskety", "", NtfyStatus.InvalidServerUrl)]
    [InlineData("", "", "", NtfyStatus.InvalidTopic)]
    [InlineData("", "mit leerzeichen", "", NtfyStatus.InvalidTopic)]
    [InlineData("", "huskety", "tk mit leerzeichen", NtfyStatus.InvalidToken)]
    public async Task SaveAsync_UngueltigeEingabe_WirdOhneAufrufAbgelehnt(string server, string topic, string token, NtfyStatus expected)
    {
        var result = await _service.SaveAsync(Input(server, topic, token), Token);

        Assert.Equal(expected, result.Status);
        Assert.Empty(_api.Calls);
    }

    [Theory]
    [InlineData("", NtfyStatus.ServerUrlRequired)]
    [InlineData("https://ntfy.example.org", NtfyStatus.Failed)]
    public async Task SaveAsync_ServerLehntAb_OhneAdresseFehltStandardadresse(string server, NtfyStatus expected)
    {
        _api.PutFailure = ApiFailure.Validation;

        Assert.Equal(expected, (await _service.SaveAsync(Input(server), Token)).Status);
    }

    [Fact]
    public async Task SaveAsync_TokenDesKontosAbgelehnt_LaesstAnmeldungAblaufen()
    {
        _api.PutFailure = ApiFailure.Unauthorized;

        var result = await _service.SaveAsync(Input(), Token);

        Assert.Equal(NtfyStatus.SessionExpired, result.Status);
        Assert.True(_credentials.Expired);
    }

    [Fact]
    public async Task TestAsync_Erfolg_SpeichertZuerstUndLaedtDanachNeu()
    {
        var result = await _service.TestAsync(Input(), Token);

        Assert.Equal(NtfyStatus.Success, result.Status);
        Assert.Equal(["put", "test", "get"], _api.Calls);
        Assert.Null(result.Settings!.LastError);
    }

    [Theory]
    [InlineData(ApiFailure.NtfyUnauthorized, ProblemTypes.NtfyUnauthorized, NtfyStatus.Unauthorized)]
    [InlineData(ApiFailure.NtfyUnreachable, ProblemTypes.NtfyUnreachable, NtfyStatus.Unreachable)]
    [InlineData(ApiFailure.OutboundBlocked, ProblemTypes.OutboundBlocked, NtfyStatus.Blocked)]
    public async Task TestAsync_ProblemType_WirdGemeldetUndAlsLetzterFehlerGezeigt(
        ApiFailure failure, string type, NtfyStatus expected)
    {
        _api.TestFailure = failure;
        _api.ErrorAfterTest = type;

        var result = await _service.TestAsync(Input(), Token);

        Assert.Equal(expected, result.Status);
        Assert.Equal(expected, result.Settings!.LastError);
    }

    [Theory]
    [InlineData(ApiFailure.Validation, NtfyStatus.ServerUrlRequired)]
    [InlineData(ApiFailure.NotFound, NtfyStatus.NotConfigured)]
    [InlineData(ApiFailure.Network, NtfyStatus.Offline)]
    [InlineData(ApiFailure.Other, NtfyStatus.Failed)]
    public async Task TestAsync_WeitereFehler_WerdenUebersetzt(ApiFailure failure, NtfyStatus expected)
    {
        _api.TestFailure = failure;

        Assert.Equal(expected, (await _service.TestAsync(Input(), Token)).Status);
    }

    [Fact]
    public async Task TestAsync_SpeichernScheitert_SendetKeineTestnachricht()
    {
        var result = await _service.TestAsync(Input(topic: "ungültig!"), Token);

        Assert.Equal(NtfyStatus.InvalidTopic, result.Status);
        Assert.DoesNotContain("test", _api.Calls);
    }

    [Theory]
    [InlineData(ApiFailure.None, NtfyStatus.Success)]
    [InlineData(ApiFailure.NotFound, NtfyStatus.Success)]
    [InlineData(ApiFailure.Network, NtfyStatus.Offline)]
    public async Task DeleteAsync_Ergebnis_WirdUebersetzt(ApiFailure failure, NtfyStatus expected)
    {
        _api.DeleteFailure = failure;

        Assert.Equal(expected, await _service.DeleteAsync(Token));
    }
}
