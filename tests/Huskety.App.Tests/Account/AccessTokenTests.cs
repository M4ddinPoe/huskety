using Huskety.App.Application.Abstractions;
using Huskety.App.Application.Account;
using Huskety.App.ViewModels.Settings;
using Huskety.Contracts;

namespace Huskety.App.Tests.Account;

public sealed class AccessTokenTests
{
    private readonly FakeAccountApi _api = new();
    private readonly FakeSecretStore _secrets = new();
    private readonly FakeAccountSettings _settings = new();
    private readonly FakeAccountService _service = new();
    private readonly CancellationToken _ct = TestContext.Current.CancellationToken;

    private async Task<AccountService> SignedInAsync()
    {
        var service = new AccountService(_api, _settings, _secrets, new FakeHostResolver("93.184.216.34"), new FakeAppVersion("0.1.0"));
        await service.SignInAsync(new SignInRequest("https://huskety.example.org", "anna", "geheimes-passwort", "Laptop", false), _ct);
        return service;
    }

    [Fact]
    public async Task CreateAccessTokenAsync_OhneSchreibrecht_FordertNurLesenAn()
    {
        var service = await SignedInAsync();

        var result = await service.CreateAccessTokenAsync("Skript", canWrite: false, null, _ct);

        Assert.Equal(AccountActionResult.Success, result.Result);
        Assert.StartsWith("hky_", result.Token, StringComparison.Ordinal);
        Assert.Equal(AccessLevels.Read, _api.LastTokenRequest!.Access);
    }

    [Fact]
    public async Task CreateAccessTokenAsync_MitSchreibrecht_FordertLesenUndSchreibenAn()
    {
        var service = await SignedInAsync();

        await service.CreateAccessTokenAsync("Skript", canWrite: true, null, _ct);

        Assert.Equal(AccessLevels.ReadWrite, _api.LastTokenRequest!.Access);
    }

    [Fact]
    public async Task CreateAccessTokenAsync_OhneAnmeldung_IstOffline()
    {
        var service = new AccountService(_api, _settings, _secrets, new FakeHostResolver(), new FakeAppVersion("0.1.0"));

        var result = await service.CreateAccessTokenAsync("Skript", false, null, _ct);

        Assert.Equal((AccountActionResult.Offline, null), (result.Result, result.Token));
    }

    [Fact]
    public async Task ListAccessTokensAsync_UebersetztRechteUndZeiten()
    {
        var service = await SignedInAsync();
        await service.CreateAccessTokenAsync("Lesen", canWrite: false, null, _ct);
        await service.CreateAccessTokenAsync("Schreiben", canWrite: true, null, _ct);

        var list = await service.ListAccessTokensAsync(_ct);

        Assert.Equal([false, true], list.Tokens.Select(token => token.CanWrite));
    }

    [Fact]
    public async Task RevokeAccessTokenAsync_RuftDenServerMitDerIdAuf()
    {
        var service = await SignedInAsync();
        await service.CreateAccessTokenAsync("Skript", false, null, _ct);
        var id = (await service.ListAccessTokensAsync(_ct)).Tokens.Single().Id;

        var result = await service.RevokeAccessTokenAsync(id, _ct);

        Assert.Equal(AccountActionResult.Success, result);
        Assert.Equal([id], _api.RevokedTokens);
    }

    [Fact]
    public async Task ListAccessTokensAsync_AbgelaufeneAnmeldung_MeldetSitzungAbgelaufen()
    {
        var service = await SignedInAsync();
        _api.NextFailure = ApiFailure.Unauthorized;

        var list = await service.ListAccessTokensAsync(_ct);

        Assert.Equal(AccountActionResult.SessionExpired, list.Result);
        Assert.Empty(list.Tokens);
    }

    [Fact]
    public async Task Create_StandardmaessigNurLesen_ZeigtTokenEinmalUndLaedtListe()
    {
        using var viewModel = new AccessTokensViewModel(_service) { Name = "Home Assistant" };

        await viewModel.CreateCommand.ExecuteAsync(null);

        Assert.Equal((false, true), (_service.LastCreated!.Value.CanWrite, viewModel.HasNewToken));
        Assert.Equal("hky_geheim", viewModel.NewToken);
        Assert.Equal("Home Assistant", Assert.Single(viewModel.Tokens).Name);
        Assert.Equal(string.Empty, viewModel.Name);
        viewModel.DismissNewTokenCommand.Execute(null);
        Assert.False(viewModel.HasNewToken);
    }

    [Fact]
    public async Task Create_MitAblaufdatum_BisEndeDesTagesGueltig()
    {
        var day = new DateTimeOffset(2027, 3, 1, 0, 0, 0, TimeSpan.FromHours(1));
        using var viewModel = new AccessTokensViewModel(_service) { Name = "Skript", ReadOnly = false, ExpiryDate = day };

        await viewModel.CreateCommand.ExecuteAsync(null);

        Assert.Equal(("Skript", true, day.AddDays(1)), _service.LastCreated);
    }

    [Fact]
    public async Task Create_Fehler_ZeigtMeldungUndKeinToken()
    {
        _service.TokenResult = AccountActionResult.Offline;
        using var viewModel = new AccessTokensViewModel(_service) { Name = "Skript" };

        await viewModel.CreateCommand.ExecuteAsync(null);

        Assert.False(viewModel.HasNewToken);
        Assert.True(viewModel.HasMessage);
    }

    [Fact]
    public async Task Revoke_EntferntDasTokenAusDerListe()
    {
        using var viewModel = new AccessTokensViewModel(_service) { Name = "Skript" };
        await viewModel.CreateCommand.ExecuteAsync(null);

        await viewModel.RevokeCommand.ExecuteAsync(viewModel.Tokens.Single());

        Assert.Empty(viewModel.Tokens);
    }

    [Fact]
    public void Clear_VergisstAuchEinAngezeigtesToken()
    {
        using var viewModel = new AccessTokensViewModel(_service) { NewToken = "hky_geheim" };

        viewModel.Clear();

        Assert.False(viewModel.HasNewToken);
    }
}
