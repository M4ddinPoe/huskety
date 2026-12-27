using Huskety.Domain.Accounts;
using Huskety.Server.Application.Abstractions;

namespace Huskety.Server.Application.Auth;

internal sealed class PasswordChangeUseCase(
    IUserRepository users,
    ISessionRepository sessions,
    IPasswordService passwords,
    ILoginThrottle throttle,
    IAccountTransaction transaction,
    TimeProvider time) : IPasswordChangeUseCase
{
    public async Task<PasswordChangeOutcome> ChangeAsync(
        Guid userId,
        Guid? keepSessionId,
        string currentPassword,
        string newPassword,
        CancellationToken cancellationToken)
    {
        if (!AccountRules.IsValidPassword(newPassword))
        {
            return PasswordChangeOutcome.NewPasswordInvalid;
        }

        var key = "password-change:" + userId.ToString("N");
        if (throttle.TryEnter(key) is not null)
        {
            return PasswordChangeOutcome.TooManyAttempts;
        }

        // Das Konto wird erst in der Transaktion (nach der Sperre) geladen und dort geprueft, damit ein
        // paralleler Passwortwechsel oder eine Sperrung nicht ueberschrieben wird.
        var hash = passwords.Hash(newPassword);
        var outcome = await transaction.RunAsync(
            () => ApplyAsync(userId, keepSessionId, currentPassword, hash, cancellationToken), cancellationToken);
        if (outcome == PasswordChangeOutcome.Changed)
        {
            throttle.Reset(key);
        }

        return outcome;
    }

    private async Task<PasswordChangeOutcome> ApplyAsync(
        Guid userId,
        Guid? keepSessionId,
        string currentPassword,
        string hash,
        CancellationToken cancellationToken)
    {
        var user = await users.FindByIdAsync(userId, cancellationToken);
        if (user is null || user.IsLocked || !passwords.Verify(user.PasswordHash, currentPassword))
        {
            return PasswordChangeOutcome.CurrentPasswordWrong;
        }

        user.ChangePassword(hash, time.GetUtcNow());
        await users.SaveAsync(cancellationToken);
        await sessions.DeleteForUserAsync(user.Id, keepSessionId, cancellationToken);
        return PasswordChangeOutcome.Changed;
    }
}
