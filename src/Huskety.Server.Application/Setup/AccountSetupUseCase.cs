using Huskety.Domain.Accounts;
using Huskety.Server.Application.Abstractions;

namespace Huskety.Server.Application.Setup;

internal sealed class AccountSetupUseCase(
    IUserRepository users,
    ISetupCodeGate gate,
    IPasswordService passwords,
    TimeProvider time) : IAccountSetupUseCase
{
    public async Task<bool> IsAdminRequiredAsync(CancellationToken cancellationToken) =>
        !await users.AnyAdminAsync(cancellationToken);

    public async Task<SetupResult> CompleteAsync(SetupInput input, CancellationToken cancellationToken)
    {
        if (await users.AnyAdminAsync(cancellationToken))
        {
            return new SetupResult(SetupOutcome.AlreadyCompleted);
        }

        if (!AccountRules.IsValidUserName(input.UserName) || !AccountRules.IsValidPassword(input.Password))
        {
            return new SetupResult(SetupOutcome.InputInvalid);
        }

        var check = gate.Redeem(input.Code, input.Source);
        switch (check.Check)
        {
            case SetupCodeCheck.Wrong:
                return new SetupResult(SetupOutcome.CodeInvalid, NewLock: check.NewLock);
            case SetupCodeCheck.Locked:
                return new SetupResult(SetupOutcome.CodeLocked, check.RetryAfter);
        }

        return new SetupResult(await CreateAdminAsync(input, cancellationToken));
    }

    private async Task<SetupOutcome> CreateAdminAsync(SetupInput input, CancellationToken cancellationToken)
    {
        var admin = User.Create(input.UserName, passwords.Hash(input.Password), UserRole.Admin, time.GetUtcNow());
        try
        {
            return await users.TryAddFirstAdminAsync(admin, cancellationToken)
                ? SetupOutcome.Created
                : SetupOutcome.AlreadyCompleted;
        }
        catch
        {
            // Der Code bleibt waehrend des Speicherns verbraucht, damit parallele Anfragen keinen zweiten Admin anlegen.
            gate.Restore();
            throw;
        }
    }
}
