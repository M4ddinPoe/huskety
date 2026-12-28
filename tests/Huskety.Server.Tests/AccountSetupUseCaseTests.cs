using System.Net;
using Huskety.Domain.Accounts;
using Huskety.Server.Application;
using Huskety.Server.Application.Abstractions;
using Huskety.Server.Application.Setup;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace Huskety.Server.Tests;

public sealed class AccountSetupUseCaseTests
{
    private const string _password = "ein-langes-passwort";

    private readonly FakeUserRepository _users = new();
    private readonly ISetupCodeGate _gate;
    private readonly IAccountSetupUseCase _useCase;

    public AccountSetupUseCaseTests()
    {
        var services = new ServiceCollection()
            .AddServerApplication()
            .AddSingleton<IUserRepository>(_users)
            .AddSingleton<IPasswordService, FakePasswordService>()
            .Replace(ServiceDescriptor.Singleton<TimeProvider>(new AdvancingTimeProvider()))
            .BuildServiceProvider();
        _gate = services.GetRequiredService<ISetupCodeGate>();
        _useCase = services.GetRequiredService<IAccountSetupUseCase>();
    }

    private async Task<SetupOutcome> CompleteAsync(string code, string password = _password) =>
        (await _useCase.CompleteAsync(
            new SetupInput(code, "Admin", password, IPAddress.Loopback), TestContext.Current.CancellationToken)).Outcome;

    [Fact]
    public async Task CompleteAsync_RichtigerCode_LegtAdminAn()
    {
        var outcome = await CompleteAsync(_gate.Issue().Code);

        Assert.Equal(SetupOutcome.Created, outcome);
        Assert.Equal(UserRole.Admin, Assert.Single(_users.Users).Role);
    }

    [Fact]
    public async Task CompleteAsync_SpeichernSchlaegtFehl_CodeBleibtGueltig()
    {
        var code = _gate.Issue().Code;
        _users.AddFailure = new TimeoutException();
        await Assert.ThrowsAsync<TimeoutException>(() => CompleteAsync(code));
        _users.AddFailure = null;

        Assert.Equal(SetupOutcome.Created, await CompleteAsync(code));
    }

    [Fact]
    public async Task CompleteAsync_ZweiteAnfrageWaehrendDesSpeicherns_LegtKeinenZweitenAdminAn()
    {
        var code = _gate.Issue().Code;
        var saving = new TaskCompletionSource();
        _users.AddGate = saving.Task;

        var first = CompleteAsync(code);
        var second = await CompleteAsync(code);
        saving.SetResult();

        Assert.Equal(SetupOutcome.CodeInvalid, second);
        Assert.Equal(SetupOutcome.Created, await first);
        Assert.Single(_users.Users);
    }

    [Fact]
    public async Task CompleteAsync_NachFuenfFalschenCodes_LiefertCodeLockedMitWartezeit()
    {
        var code = _gate.Issue().Code;
        for (var attempt = 0; attempt < 5; attempt++)
        {
            Assert.Equal(SetupOutcome.CodeInvalid, await CompleteAsync("AAAA-AAAA-AAAA"));
        }

        var locked = await _useCase.CompleteAsync(
            new SetupInput(code, "Admin", _password, IPAddress.Loopback), TestContext.Current.CancellationToken);

        Assert.Equal(new SetupResult(SetupOutcome.CodeLocked, TimeSpan.FromMinutes(15)), locked);
    }

    [Fact]
    public async Task CompleteAsync_UngueltigesPasswort_VerbrauchtDenCodeNicht()
    {
        var code = _gate.Issue().Code;

        Assert.Equal(SetupOutcome.InputInvalid, await CompleteAsync(code, "kurz"));
        Assert.Equal(SetupOutcome.Created, await CompleteAsync(code));
    }

    [Fact]
    public async Task CompleteAsync_AdminEntstehtWaehrendDesSpeicherns_LiefertAlreadyCompleted()
    {
        var code = _gate.Issue().Code;
        _users.Users.Add(User.Create("Anderer", "hash", UserRole.Admin, DateTimeOffset.UnixEpoch));
        _users.HideExistingAdmins = true;

        Assert.Equal(SetupOutcome.AlreadyCompleted, await CompleteAsync(code));
        Assert.Single(_users.Users);
    }

    [Fact]
    public async Task CompleteAsync_AdminVorhanden_LiefertAlreadyCompleted()
    {
        await CompleteAsync(_gate.Issue().Code);

        Assert.Equal(SetupOutcome.AlreadyCompleted, await CompleteAsync(_gate.Issue().Code));
    }
}
