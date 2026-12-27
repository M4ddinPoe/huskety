using Huskety.Domain.Accounts;
using Huskety.Server.Application;
using Huskety.Server.Application.Abstractions;
using Huskety.Server.Application.Auth;
using Microsoft.Extensions.DependencyInjection;

namespace Huskety.Server.Tests;

public sealed class SessionManagementTests
{
    private const string _password = "ein-langes-passwort";

    private readonly FakeUserRepository _users = new();
    private readonly FakeSessionRepository _sessions = new();
    private readonly ServiceProvider _services;
    private readonly CancellationToken _ct = TestContext.Current.CancellationToken;

    public SessionManagementTests()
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

    private User AddUser(string name)
    {
        var user = User.Create(name, "hash:" + _password, UserRole.User, DateTimeOffset.UtcNow, false);
        _users.Users.Add(user);
        return user;
    }

    [Fact]
    public async Task LoginAsync_MitGeraetename_SpeichertDenGetrimmtenNamen()
    {
        AddUser("anna");

        await _services.GetRequiredService<ILoginUseCase>().LoginAsync("anna", _password, "  Laptop  ", _ct);

        Assert.Equal("Laptop", Assert.Single(_sessions.Sessions).DeviceName);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("   ")]
    public void NormalizeDeviceName_Leer_WirdUnbekanntesGeraet(string? name)
    {
        Assert.Equal(Session.UnknownDevice, Session.NormalizeDeviceName(name));
    }

    [Fact]
    public void NormalizeDeviceName_ZuLang_WirdAuf100ZeichenGekuerzt()
    {
        Assert.Equal(Session.MaxDeviceNameLength, Session.NormalizeDeviceName(new string('x', 300)).Length);
    }

    [Fact]
    public async Task ListAsync_MehrereGeraete_MarkiertDieEigeneUndZeigtKeineFremden()
    {
        var anna = AddUser("anna");
        var bert = AddUser("bert");
        var own = Session.Start(anna.Id, "h1", DateTimeOffset.UtcNow, "Handy");
        _sessions.Sessions.Add(own);
        _sessions.Sessions.Add(Session.Start(anna.Id, "h2", DateTimeOffset.UtcNow, "Laptop"));
        _sessions.Sessions.Add(Session.Start(bert.Id, "h3", DateTimeOffset.UtcNow, "Fremd"));

        var list = await _services.GetRequiredService<ISessionManagementUseCase>().ListAsync(anna.Id, own.Id, _ct);

        Assert.Equal(2, list.Count);
        Assert.Equal(own.Id, Assert.Single(list, session => session.Current).Id);
        Assert.DoesNotContain(list, session => session.DeviceName == "Fremd");
    }

    [Fact]
    public async Task EndAsync_EigenesGeraet_MeldetNurDiesesAb()
    {
        var anna = AddUser("anna");
        var first = Session.Start(anna.Id, "h1", DateTimeOffset.UtcNow, "Handy");
        var second = Session.Start(anna.Id, "h2", DateTimeOffset.UtcNow, "Laptop");
        _sessions.Sessions.AddRange([first, second]);

        var ended = await _services.GetRequiredService<ISessionManagementUseCase>().EndAsync(anna.Id, first.Id, _ct);

        Assert.True(ended);
        Assert.Equal(second, Assert.Single(_sessions.Sessions));
        Assert.Null(await _services.GetRequiredService<IAuthenticationUseCase>().AuthenticateSessionAsync("h1", _ct));
    }

    [Fact]
    public async Task EndAsync_FremdeSitzung_WirdAbgewiesenUndBleibtBestehen()
    {
        var anna = AddUser("anna");
        var bert = AddUser("bert");
        var foreign = Session.Start(bert.Id, "h3", DateTimeOffset.UtcNow, "Fremd");
        _sessions.Sessions.Add(foreign);

        var ended = await _services.GetRequiredService<ISessionManagementUseCase>().EndAsync(anna.Id, foreign.Id, _ct);

        Assert.False(ended);
        Assert.Single(_sessions.Sessions);
    }

    [Fact]
    public async Task ListAsync_AbgelaufeneSitzung_WirdNichtGezeigt()
    {
        var anna = AddUser("anna");
        var longAgo = DateTimeOffset.UtcNow - Session.Lifetime - TimeSpan.FromDays(1);
        _sessions.Sessions.Add(Session.Start(anna.Id, "alt", longAgo, "Alt"));

        var list = await _services.GetRequiredService<ISessionManagementUseCase>().ListAsync(anna.Id, null, _ct);

        Assert.Empty(list);
    }
}
