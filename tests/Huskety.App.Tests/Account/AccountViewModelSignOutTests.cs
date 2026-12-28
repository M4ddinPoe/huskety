using Huskety.App.Application.Account;
using Huskety.App.Resources;
using Huskety.App.ViewModels.Settings;
using Microsoft.Data.Sqlite;

namespace Huskety.App.Tests.Account;

/// <summary>US-410: Abmelden aus dem Konto-Bereich, mit Warnung bei noch nicht uebertragenen Aenderungen.</summary>
public sealed class AccountViewModelSignOutTests
{
    private readonly FakeAccountService _account = new() { State = AccountState.SignedIn };
    private readonly FakeSignOutService _signOut = new();

    private AccountViewModel Create() => new(_account, _signOut);

    [Fact]
    public async Task SignOutCommand_AllesUebertragen_MeldetOhneNachfrageAb()
    {
        var viewModel = Create();

        await viewModel.SignOutCommand.ExecuteAsync(null);

        Assert.Equal(1, _signOut.SignOuts);
        Assert.False(viewModel.IsConfirmingSignOut);
        Assert.False(viewModel.IsBusy);
    }

    [Theory]
    [InlineData(1, nameof(Strings.AccountSignOutUnsentOne))]
    [InlineData(3, nameof(Strings.AccountSignOutUnsentMany))]
    public async Task SignOutCommand_NichtUebertrageneAenderungen_WarntUndMeldetNichtAb(int unsent, string expectedKey)
    {
        _signOut.Unsent = unsent;
        var viewModel = Create();

        await viewModel.SignOutCommand.ExecuteAsync(null);

        Assert.Equal(0, _signOut.SignOuts);
        Assert.True(viewModel.IsConfirmingSignOut);
        Assert.Equal(Strings.Format(expectedKey, unsent), viewModel.UnsentText);
    }

    [Fact]
    public async Task ConfirmSignOutCommand_NachDerWarnung_MeldetAbUndSchliesstWarnung()
    {
        _signOut.Unsent = 2;
        var viewModel = Create();
        await viewModel.SignOutCommand.ExecuteAsync(null);

        await viewModel.ConfirmSignOutCommand.ExecuteAsync(null);

        Assert.Equal(1, _signOut.SignOuts);
        Assert.False(viewModel.IsConfirmingSignOut);
    }

    [Fact]
    public async Task CancelSignOutCommand_NachDerWarnung_BleibtAngemeldet()
    {
        _signOut.Unsent = 2;
        var viewModel = Create();
        await viewModel.SignOutCommand.ExecuteAsync(null);

        viewModel.CancelSignOutCommand.Execute(null);

        Assert.False(viewModel.IsConfirmingSignOut);
        Assert.Equal(0, _signOut.SignOuts);
    }

    [Fact]
    public async Task SignOutCommand_LoeschenScheitert_ZeigtNachrichtStattAbsturz()
    {
        _signOut.Failure = new SqliteException("gesperrt", 5);
        var viewModel = Create();

        await viewModel.SignOutCommand.ExecuteAsync(null);

        Assert.Equal(Strings.AccountErrorFailed, viewModel.Message);
        Assert.False(viewModel.IsBusy);
    }

    [Fact]
    public async Task ConfirmSignOutCommand_AbmeldenLaeuftNoch_StartetKeinZweitesAbmelden()
    {
        var hold = new TaskCompletionSource();
        _signOut.Hold = hold.Task;
        var viewModel = Create();

        var first = viewModel.SignOutCommand.ExecuteAsync(null);
        await viewModel.ConfirmSignOutCommand.ExecuteAsync(null);
        Assert.True(viewModel.IsBusy);
        hold.SetResult();
        await first;

        Assert.Equal(1, _signOut.SignOuts);
        Assert.False(viewModel.IsBusy);
    }

    [Fact]
    public async Task EndDeviceCommand_EigenesGeraet_MeldetUeberDasVollstaendigeAbmeldenAb()
    {
        _signOut.Unsent = 1;
        var viewModel = Create();
        var current = new DeviceItemViewModel(new DeviceDto(Guid.NewGuid(), "Laptop", DateTimeOffset.UnixEpoch, true));

        await viewModel.EndDeviceCommand.ExecuteAsync(current);

        Assert.True(viewModel.IsConfirmingSignOut);
        Assert.Equal(0, _signOut.SignOuts);
    }
}
