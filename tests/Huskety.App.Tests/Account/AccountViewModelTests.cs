using Huskety.App.Application.Abstractions;
using Huskety.App.Application.Account;
using Huskety.App.Resources;
using Huskety.App.ViewModels.Settings;

namespace Huskety.App.Tests.Account;

public sealed class AccountViewModelTests
{
    private readonly FakeAccountService _account = new();
    private readonly FakeSignOutService _signOut = new();

    private AccountViewModel Create() => new(_account, _signOut) { Password = "geheimes-passwort" };

    [Theory]
    [InlineData(SignInResult.InvalidAddress)]
    [InlineData(SignInResult.InsecureAddress)]
    [InlineData(SignInResult.ServerUnreachable)]
    [InlineData(SignInResult.AppTooOld)]
    [InlineData(SignInResult.InvalidCredentials)]
    [InlineData(SignInResult.Locked)]
    [InlineData(SignInResult.Failed)]
    public async Task SignInCommand_Fehlerergebnis_ZeigtNachrichtUndBehaeltPasswort(SignInResult result)
    {
        _account.SignInResult = result;
        var viewModel = Create();

        await viewModel.SignInCommand.ExecuteAsync(null);

        Assert.True(viewModel.ShowError);
        Assert.False(viewModel.ShowSuccess);
        Assert.Equal("geheimes-passwort", viewModel.Password);
        Assert.False(viewModel.NeedsConfirmation);
        Assert.False(viewModel.IsBusy);
    }

    [Fact]
    public async Task SignInCommand_Erfolg_LeertPasswortUndZeigtErfolg()
    {
        var viewModel = Create();

        await viewModel.SignInCommand.ExecuteAsync(null);

        Assert.Equal(string.Empty, viewModel.Password);
        Assert.Equal(Strings.AccountSignInSucceeded, viewModel.Message);
        Assert.True(viewModel.ShowSuccess);
        Assert.False(viewModel.ShowError);
        Assert.False(viewModel.NeedsConfirmation);
    }

    [Fact]
    public async Task SignInCommand_FehlerNachErfolg_ZeigtFehlerStattErfolg()
    {
        var viewModel = Create();
        await viewModel.SignInCommand.ExecuteAsync(null);
        _account.SignInResult = SignInResult.ServerUnreachable;

        await viewModel.SignInCommand.ExecuteAsync(null);

        Assert.Equal(Strings.AccountErrorUnreachable, viewModel.Message);
        Assert.True(viewModel.ShowError);
        Assert.False(viewModel.ShowSuccess);
    }

    [Fact]
    public async Task ChangePasswordCommand_Erfolg_ZeigtErfolgUndLeertFelder()
    {
        var viewModel = Create();
        viewModel.CurrentPassword = "altes-passwort";
        viewModel.NewPassword = "neues-passwort";

        await viewModel.ChangePasswordCommand.ExecuteAsync(null);

        Assert.Equal(Strings.AccountPasswordChanged, viewModel.Message);
        Assert.True(viewModel.ShowSuccess);
        Assert.Equal(string.Empty, viewModel.CurrentPassword);
        Assert.Equal(string.Empty, viewModel.NewPassword);
    }

    [Fact]
    public async Task ChangePasswordCommand_Abgelehnt_ZeigtFehlerUndBehaeltFelder()
    {
        _account.PasswordResult = AccountActionResult.Rejected;
        var viewModel = Create();
        viewModel.CurrentPassword = "altes-passwort";

        await viewModel.ChangePasswordCommand.ExecuteAsync(null);

        Assert.Equal(Strings.AccountPasswordRejected, viewModel.Message);
        Assert.True(viewModel.ShowError);
        Assert.False(viewModel.ShowSuccess);
        Assert.Equal("altes-passwort", viewModel.CurrentPassword);
    }

    [Fact]
    public async Task SignInCommand_PasswortwechselNoetig_UebernimmtPasswortAlsBisheriges()
    {
        _account.SignInResult = SignInResult.PasswordChangeRequired;
        var viewModel = Create();

        await viewModel.SignInCommand.ExecuteAsync(null);

        Assert.Equal("geheimes-passwort", viewModel.CurrentPassword);
        Assert.Equal(string.Empty, viewModel.Password);
        Assert.Equal(Strings.AccountPasswordChangeRequired, viewModel.Message);
    }

    [Fact]
    public async Task ConfirmInsecureCommand_NachBestaetigung_MeldetMitBestaetigungAnUndSchliesstFrage()
    {
        _account.SignInResult = SignInResult.NeedsConfirmation;
        var viewModel = Create();
        await viewModel.SignInCommand.ExecuteAsync(null);
        Assert.True(viewModel.NeedsConfirmation);
        Assert.Equal(Strings.AccountConfirmHttp, viewModel.Message);

        _account.SignInResult = SignInResult.Success;
        await viewModel.ConfirmInsecureCommand.ExecuteAsync(null);

        Assert.Equal([false, true], _account.Confirmations);
        Assert.False(viewModel.NeedsConfirmation);
    }

    [Fact]
    public async Task CancelConfirmationCommand_Frageoffen_SchliesstFrage()
    {
        _account.SignInResult = SignInResult.NeedsConfirmation;
        var viewModel = Create();
        await viewModel.SignInCommand.ExecuteAsync(null);

        viewModel.CancelConfirmationCommand.Execute(null);

        Assert.False(viewModel.NeedsConfirmation);
    }

    [Fact]
    public async Task SignInCommand_SpeicherFehler_ZeigtNachrichtStattAbsturz()
    {
        _account.SignInException = new SecretStoreException("kein Dienst");
        var viewModel = Create();

        await viewModel.SignInCommand.ExecuteAsync(null);

        Assert.Equal(Strings.AccountErrorFailed, viewModel.Message);
        Assert.False(viewModel.IsBusy);
    }

    [Fact]
    public async Task SignInCommand_Abbruch_BleibtStill()
    {
        _account.SignInException = new OperationCanceledException();
        var viewModel = Create();

        await viewModel.SignInCommand.ExecuteAsync(null);

        Assert.Equal(string.Empty, viewModel.Message);
        Assert.False(viewModel.IsBusy);
    }

    [Theory]
    [InlineData(AccountActionResult.Offline, nameof(Strings.AccountOffline))]
    [InlineData(AccountActionResult.Locked, nameof(Strings.AccountErrorLocked))]
    [InlineData(AccountActionResult.SessionExpired, nameof(Strings.SessionExpiredTitle))]
    [InlineData(AccountActionResult.Failed, nameof(Strings.AccountActionFailed))]
    [InlineData(AccountActionResult.Rejected, nameof(Strings.AccountActionFailed))]
    [InlineData(AccountActionResult.PasswordChangeRequired, nameof(Strings.AccountPasswordChangeRequired))]
    public async Task SignInCommand_GeraeteListeScheitert_ZeigtHinweis(AccountActionResult devices, string expectedKey)
    {
        _account.DevicesResult = devices;
        var viewModel = Create();

        await viewModel.SignInCommand.ExecuteAsync(null);

        Assert.Equal(Strings.Format(expectedKey), viewModel.Message);
        Assert.Empty(viewModel.Devices);
    }
}
