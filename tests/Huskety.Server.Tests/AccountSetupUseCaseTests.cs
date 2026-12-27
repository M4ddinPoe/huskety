using Huskety.Domain.Accounts;
using Huskety.Server.Application;
using Huskety.Server.Application.Abstractions;
using Huskety.Server.Application.Setup;
using Microsoft.Extensions.DependencyInjection;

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
            .BuildServiceProvider();
        _gate = services.GetRequiredService<ISetupCodeGate>();
        _useCase = services.GetRequiredService<IAccountSetupUseCase>();
    }

    private Task<SetupOutcome> CompleteAsync(string code, string password = _password) =>
        _useCase.CompleteAsync(code, "Admin", password, TestContext.Current.CancellationToken);

    [Fact]
    public async Task CompleteAsync_RichtigerCode_LegtAdminAn()
    {
        var outcome = await CompleteAsync(_gate.Issue());

        Assert.Equal(SetupOutcome.Created, outcome);
        Assert.Equal(UserRole.Admin, Assert.Single(_users.Users).Role);
    }

    [Fact]
    public async Task CompleteAsync_SpeichernSchlaegtFehl_CodeBleibtGueltig()
    {
        var code = _gate.Issue();
        _users.AddFailure = new TimeoutException();
        await Assert.ThrowsAsync<TimeoutException>(() => CompleteAsync(code));
        _users.AddFailure = null;

        Assert.Equal(SetupOutcome.Created, await CompleteAsync(code));
    }

    [Fact]
    public async Task CompleteAsync_ZweiteAnfrageWaehrendDesSpeicherns_LegtKeinenZweitenAdminAn()
    {
        var code = _gate.Issue();
        var saving = new TaskCompletionSource();
        _users.AddGate = saving.Task;

        var first = CompleteAsync(code);
        var second = await CompleteAsync(code);
        saving.SetResult();

        Assert.Equal(SetupOutcome.CodeLocked, second);
        Assert.Equal(SetupOutcome.Created, await first);
        Assert.Single(_users.Users);
    }

    [Fact]
    public async Task CompleteAsync_UngueltigesPasswort_VerbrauchtDenCodeNicht()
    {
        var code = _gate.Issue();

        Assert.Equal(SetupOutcome.InputInvalid, await CompleteAsync(code, "kurz"));
        Assert.Equal(SetupOutcome.Created, await CompleteAsync(code));
    }

    [Fact]
    public async Task CompleteAsync_AdminEntstehtWaehrendDesSpeicherns_LiefertAlreadyCompleted()
    {
        var code = _gate.Issue();
        _users.Users.Add(User.Create("Anderer", "hash", UserRole.Admin, DateTimeOffset.UnixEpoch));
        _users.HideExistingAdmins = true;

        Assert.Equal(SetupOutcome.AlreadyCompleted, await CompleteAsync(code));
        Assert.Single(_users.Users);
    }

    [Fact]
    public async Task CompleteAsync_AdminVorhanden_LiefertAlreadyCompleted()
    {
        await CompleteAsync(_gate.Issue());

        Assert.Equal(SetupOutcome.AlreadyCompleted, await CompleteAsync(_gate.Issue()));
    }
}
