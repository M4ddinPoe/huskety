using Huskety.Domain.Accounts;
using Huskety.Server.Application;
using Huskety.Server.Application.Abstractions;
using Huskety.Server.Application.Accounts;
using Microsoft.Extensions.DependencyInjection;

namespace Huskety.Server.Tests;

public sealed class AccountAdminUseCaseTests
{
    private static readonly DateTimeOffset _now = new(2026, 12, 24, 12, 0, 0, TimeSpan.Zero);

    private readonly FakeUserRepository _users = new();
    private readonly FakeSessionRepository _sessions = new();
    private readonly IAccountAdminUseCase _useCase;
    private readonly CancellationToken _ct = TestContext.Current.CancellationToken;

    public AccountAdminUseCaseTests()
    {
        var storage = new FakeAccountStorage(_users, _sessions);
        var services = new ServiceCollection()
            .AddServerApplication()
            .AddSingleton<IUserRepository>(_users)
            .AddSingleton<ISessionRepository>(_sessions)
            .AddSingleton<IAccountTransaction>(storage)
            .AddSingleton<IAccountDataEraser>(storage)
            .AddSingleton<IPasswordService, FakePasswordService>()
            .BuildServiceProvider();
        _useCase = services.GetRequiredService<IAccountAdminUseCase>();
    }

    private User AddUser(string name, UserRole role = UserRole.User)
    {
        var user = User.Create(name, "hash:x", role, _now);
        _users.Users.Add(user);
        _sessions.Sessions.Add(Session.Start(user.Id, "hash-" + name, _now));
        return user;
    }

    [Fact]
    public async Task CreateAsync_GueltigerName_LegtNutzerMitEinmalPasswortAn()
    {
        var result = await _useCase.CreateAsync("Anna", _ct);

        Assert.Equal(AccountOutcome.Done, result.Outcome);
        Assert.Equal(16, result.OneTimePassword?.Length);
        var user = Assert.Single(_users.Users);
        Assert.Equal(UserRole.User, user.Role);
        Assert.True(user.MustChangePassword);
        Assert.Equal("hash:" + result.OneTimePassword, user.PasswordHash);
    }

    [Theory]
    [InlineData("ab")]
    [InlineData("name mit leerzeichen")]
    [InlineData("umlaut-ä")]
    [InlineData("abcdefghijklmnopqrstuvwxyz0123456")]
    public async Task CreateAsync_UngueltigerName_WirdAbgewiesen(string name)
    {
        var result = await _useCase.CreateAsync(name, _ct);

        Assert.Equal(AccountOutcome.InvalidUserName, result.Outcome);
        Assert.Empty(_users.Users);
    }

    [Fact]
    public async Task CreateAsync_NameNurInAndererSchreibweiseVorhanden_IstVergeben()
    {
        AddUser("maddin");

        var result = await _useCase.CreateAsync("Maddin", _ct);

        Assert.Equal(AccountOutcome.NameTaken, result.Outcome);
    }

    [Fact]
    public async Task LockAsync_AnderesKonto_SperrtUndBeendetAlleSitzungen()
    {
        var admin = AddUser("admin", UserRole.Admin);
        var user = AddUser("anna");
        var stamp = user.SecurityStamp;

        var outcome = await _useCase.LockAsync(admin.Id, user.Id, _ct);

        Assert.Equal(AccountOutcome.Done, outcome);
        Assert.True(user.IsLocked);
        Assert.NotEqual(stamp, user.SecurityStamp);
        Assert.DoesNotContain(_sessions.Sessions, session => session.UserId == user.Id);
        Assert.Contains(_sessions.Sessions, session => session.UserId == admin.Id);
    }

    [Fact]
    public async Task LockAsync_EigenesKonto_WirdAbgewiesen()
    {
        AddUser("admin1", UserRole.Admin);
        var second = AddUser("admin2", UserRole.Admin);

        var outcome = await _useCase.LockAsync(second.Id, second.Id, _ct);

        Assert.Equal(AccountOutcome.OwnAccount, outcome);
        Assert.False(second.IsLocked);
    }

    [Fact]
    public async Task LockAsync_LetzterAdmin_WirdAbgewiesen()
    {
        var onlyAdmin = AddUser("admin", UserRole.Admin);

        var outcome = await _useCase.LockAsync(Guid.NewGuid(), onlyAdmin.Id, _ct);

        Assert.Equal(AccountOutcome.LastAdmin, outcome);
        Assert.False(onlyAdmin.IsLocked);
    }

    [Fact]
    public async Task DeleteAsync_LetzterAdmin_WirdAbgewiesen()
    {
        var onlyAdmin = AddUser("admin", UserRole.Admin);

        var outcome = await _useCase.DeleteAsync(Guid.NewGuid(), onlyAdmin.Id, "admin", _ct);

        Assert.Equal(AccountOutcome.LastAdmin, outcome);
        Assert.Contains(onlyAdmin, _users.Users);
    }

    [Fact]
    public async Task SetRoleAsync_LetzterAdminHerabstufen_WirdAbgewiesen()
    {
        var onlyAdmin = AddUser("admin", UserRole.Admin);

        var outcome = await _useCase.SetRoleAsync(Guid.NewGuid(), onlyAdmin.Id, UserRole.User, _ct);

        Assert.Equal(AccountOutcome.LastAdmin, outcome);
        Assert.Equal(UserRole.Admin, onlyAdmin.Role);
    }

    [Fact]
    public async Task SetRoleAsync_ZweiterAdmin_KannHerabgestuftWerdenUndLaestSitzungenEnden()
    {
        var first = AddUser("admin1", UserRole.Admin);
        var second = AddUser("admin2", UserRole.Admin);

        var outcome = await _useCase.SetRoleAsync(first.Id, second.Id, UserRole.User, _ct);

        Assert.Equal(AccountOutcome.Done, outcome);
        Assert.Equal(UserRole.User, second.Role);
        Assert.DoesNotContain(_sessions.Sessions, session => session.UserId == second.Id);
    }

    [Fact]
    public async Task SetRoleAsync_EigenesKontoHerabstufen_WirdAbgewiesen()
    {
        AddUser("admin1", UserRole.Admin);
        var second = AddUser("admin2", UserRole.Admin);

        var outcome = await _useCase.SetRoleAsync(second.Id, second.Id, UserRole.User, _ct);

        Assert.Equal(AccountOutcome.OwnAccount, outcome);
    }

    [Fact]
    public async Task ResetPasswordAsync_ExistierendesKonto_SetztEinmalPasswortUndBeendetSitzungen()
    {
        var user = AddUser("anna");

        var result = await _useCase.ResetPasswordAsync(user.Id, _ct);

        Assert.Equal(AccountOutcome.Done, result.Outcome);
        Assert.Equal("hash:" + result.OneTimePassword, user.PasswordHash);
        Assert.True(user.MustChangePassword);
        Assert.Empty(_sessions.Sessions);
    }

    [Fact]
    public async Task ResetPasswordAsync_UnbekanntesKonto_LiefertKeinPasswort()
    {
        var result = await _useCase.ResetPasswordAsync(Guid.NewGuid(), _ct);

        Assert.Equal(AccountOutcome.NotFound, result.Outcome);
        Assert.Null(result.OneTimePassword);
    }

    [Fact]
    public async Task DeleteAsync_FalscheBestaetigung_LoeschtNichts()
    {
        var admin = AddUser("admin", UserRole.Admin);
        var user = AddUser("anna");

        var outcome = await _useCase.DeleteAsync(admin.Id, user.Id, "ann", _ct);

        Assert.Equal(AccountOutcome.ConfirmationMismatch, outcome);
        Assert.Contains(user, _users.Users);
    }

    [Fact]
    public async Task DeleteAsync_NameEingetippt_LoeschtKontoUndSitzungen()
    {
        var admin = AddUser("admin", UserRole.Admin);
        var user = AddUser("Anna");

        var outcome = await _useCase.DeleteAsync(admin.Id, user.Id, "anna", _ct);

        Assert.Equal(AccountOutcome.Done, outcome);
        Assert.DoesNotContain(user, _users.Users);
        Assert.DoesNotContain(_sessions.Sessions, session => session.UserId == user.Id);
    }

    [Fact]
    public async Task UnlockAsync_GesperrtesKonto_IstWiederAktiv()
    {
        var admin = AddUser("admin", UserRole.Admin);
        var user = AddUser("anna");
        await _useCase.LockAsync(admin.Id, user.Id, _ct);

        var outcome = await _useCase.UnlockAsync(user.Id, _ct);

        Assert.Equal(AccountOutcome.Done, outcome);
        Assert.False(user.IsLocked);
    }

    [Fact]
    public async Task ListAsync_ZeigtNurKontodaten()
    {
        AddUser("anna");

        var list = await _useCase.ListAsync(_ct);

        Assert.Equal("anna", Assert.Single(list).UserName);
    }
}
