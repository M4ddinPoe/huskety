using Huskety.Domain.Accounts;
using Huskety.Server.Application;
using Huskety.Server.Application.Abstractions;
using Huskety.Server.Application.Accounts;
using Huskety.Server.Application.Auth;
using Microsoft.Extensions.DependencyInjection;

namespace Huskety.Server.Tests;

public sealed class AuthenticationUseCaseTests
{
    private const string _password = "ein-langes-passwort";

    private readonly FakeUserRepository _users = new();
    private readonly FakeSessionRepository _sessions = new();
    private readonly ServiceProvider _services;
    private readonly CancellationToken _ct = TestContext.Current.CancellationToken;

    public AuthenticationUseCaseTests()
    {
        var storage = new FakeAccountStorage(_users, _sessions);
        _services = new ServiceCollection()
            .AddServerApplication()
            .AddSingleton<IUserRepository>(_users)
            .AddSingleton<ISessionRepository>(_sessions)
            .AddSingleton<IAccountTransaction>(storage)
            .AddSingleton<IAccountDataEraser>(storage)
            .AddSingleton<IPasswordService, FakePasswordService>()
            .BuildServiceProvider();
    }

    private T Get<T>() where T : notnull => _services.GetRequiredService<T>();

    private User AddUser(string name, UserRole role = UserRole.User, bool mustChange = false)
    {
        var user = User.Create(name, "hash:" + _password, role, DateTimeOffset.UtcNow, mustChange);
        _users.Users.Add(user);
        return user;
    }

    [Fact]
    public async Task LoginAsync_GesperrtesKonto_WirdWieFalschesPasswortAbgewiesen()
    {
        var user = AddUser("anna");
        user.Lock(DateTimeOffset.UtcNow);

        var outcome = await Get<ILoginUseCase>().LoginAsync("anna", _password, null, _ct);

        Assert.Equal(LoginOutcome.Rejected, outcome);
        Assert.Empty(_sessions.Sessions);
    }

    [Fact]
    public async Task LoginAsync_EinmalPasswort_MeldetPasswortwechselAn()
    {
        AddUser("anna", mustChange: true);

        var outcome = await Get<ILoginUseCase>().LoginAsync("anna", _password, null, _ct);

        Assert.True(outcome.Result?.MustChangePassword);
    }

    [Fact]
    public async Task AuthenticateSessionAsync_NachDemSperren_LiefertNichts()
    {
        AddUser("anna");
        var login = await Get<ILoginUseCase>().LoginAsync("anna", _password, null, _ct);
        var token = login.Result!.Token;
        Assert.NotNull(await Get<IAuthenticationUseCase>().AuthenticateSessionAsync(token, _ct));
        var admin = AddUser("admin", UserRole.Admin);

        await Get<IAccountAdminUseCase>().LockAsync(admin.Id, _users.Users[0].Id, _ct);

        Assert.Null(await Get<IAuthenticationUseCase>().AuthenticateSessionAsync(token, _ct));
    }

    [Fact]
    public async Task AuthenticateSessionAsync_AbgelaufeneSitzung_LiefertNichts()
    {
        var user = AddUser("anna");
        var longAgo = DateTimeOffset.UtcNow - Session.Lifetime - TimeSpan.FromDays(1);
        _sessions.Sessions.Add(Session.Start(user.Id, SessionToken.Hash("alt"), longAgo));

        Assert.Null(await Get<IAuthenticationUseCase>().AuthenticateSessionAsync("alt", _ct));
    }

    [Fact]
    public async Task SignInAdminAsync_NutzerOhneAdminRolle_WirdAbgewiesen()
    {
        AddUser("anna");

        var outcome = await Get<IAuthenticationUseCase>().SignInAdminAsync("anna", _password, _ct);

        Assert.Null(outcome.Identity);
    }

    [Fact]
    public async Task SignInAdminAsync_Admin_MeldetAn()
    {
        AddUser("admin", UserRole.Admin);

        var outcome = await Get<IAuthenticationUseCase>().SignInAdminAsync("admin", _password, _ct);

        Assert.True(outcome.Identity?.IsAdmin);
    }

    [Fact]
    public async Task ValidateAdminAsync_NachHerabstufen_LiefertNichts()
    {
        var first = AddUser("admin1", UserRole.Admin);
        var second = AddUser("admin2", UserRole.Admin);
        var stamp = second.SecurityStamp;
        Assert.NotNull(await Get<IAuthenticationUseCase>().ValidateAdminAsync(second.Id, stamp, _ct));

        await Get<IAccountAdminUseCase>().SetRoleAsync(first.Id, second.Id, UserRole.User, _ct);

        Assert.Null(await Get<IAuthenticationUseCase>().ValidateAdminAsync(second.Id, stamp, _ct));
    }

    [Fact]
    public async Task ChangeAsync_RichtigesPasswort_BeendetAndereSitzungenAberNichtDieEigene()
    {
        var user = AddUser("anna", mustChange: true);
        var own = Session.Start(user.Id, "own", DateTimeOffset.UtcNow);
        _sessions.Sessions.Add(own);
        _sessions.Sessions.Add(Session.Start(user.Id, "other", DateTimeOffset.UtcNow));

        var outcome = await Get<IPasswordChangeUseCase>().ChangeAsync(user.Id, own.Id, _password, "ein-neues-passwort", _ct);

        Assert.Equal(PasswordChangeOutcome.Changed, outcome);
        Assert.False(user.MustChangePassword);
        Assert.Equal(own, Assert.Single(_sessions.Sessions));
    }

    [Fact]
    public async Task ChangeAsync_ZuKurzesNeuesPasswort_WirdAbgewiesen()
    {
        var user = AddUser("anna");

        var outcome = await Get<IPasswordChangeUseCase>().ChangeAsync(user.Id, null, _password, "kurz", _ct);

        Assert.Equal(PasswordChangeOutcome.NewPasswordInvalid, outcome);
    }

    [Fact]
    public async Task LoginAsync_AltkontoMitLeerzeichenImNamen_MeldetAn()
    {
        AddUser("anna maria");

        var outcome = await Get<ILoginUseCase>().LoginAsync("anna maria", _password, null, _ct);

        Assert.NotNull(outcome.Result);
    }

    [Fact]
    public async Task ChangeAsync_ZuvieleFalscheVersuche_WirdGedrosselt()
    {
        var user = AddUser("anna");
        var useCase = Get<IPasswordChangeUseCase>();
        var last = PasswordChangeOutcome.CurrentPasswordWrong;

        for (var attempt = 0; attempt < 10; attempt++)
        {
            last = await useCase.ChangeAsync(user.Id, null, "falsch-falsch", "ein-neues-passwort", _ct);
        }

        Assert.Equal(PasswordChangeOutcome.TooManyAttempts, last);
        Assert.Equal(PasswordChangeOutcome.TooManyAttempts, await useCase.ChangeAsync(user.Id, null, _password, "ein-neues-passwort", _ct));
    }

    [Fact]
    public async Task ChangeAsync_GesperrtesKonto_WirdAbgewiesen()
    {
        var user = AddUser("anna");
        user.Lock(DateTimeOffset.UtcNow);

        var outcome = await Get<IPasswordChangeUseCase>().ChangeAsync(user.Id, null, _password, "ein-neues-passwort", _ct);

        Assert.Equal(PasswordChangeOutcome.CurrentPasswordWrong, outcome);
    }

    [Fact]
    public async Task ChangeAsync_FalschesBisherigesPasswort_WirdAbgewiesen()
    {
        var user = AddUser("anna");

        var outcome = await Get<IPasswordChangeUseCase>().ChangeAsync(user.Id, null, "falsch-falsch", "ein-neues-passwort", _ct);

        Assert.Equal(PasswordChangeOutcome.CurrentPasswordWrong, outcome);
    }
}
