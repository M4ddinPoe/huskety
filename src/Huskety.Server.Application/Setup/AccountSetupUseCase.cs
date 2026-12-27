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

    public async Task<SetupOutcome> CompleteAsync(
        string code,
        string userName,
        string password,
        CancellationToken cancellationToken)
    {
        if (await users.AnyAdminAsync(cancellationToken))
        {
            return SetupOutcome.AlreadyCompleted;
        }

        if (!AccountRules.IsValidUserName(userName) || !AccountRules.IsValidPassword(password))
        {
            return SetupOutcome.InputInvalid;
        }

        switch (gate.Redeem(code))
        {
            case SetupCodeCheck.Wrong:
                return SetupOutcome.CodeInvalid;
            case SetupCodeCheck.Locked:
                return SetupOutcome.CodeLocked;
        }

        var admin = User.Create(userName, passwords.Hash(password), UserRole.Admin, time.GetUtcNow());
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
