using Huskety.Domain.Accounts;
using Huskety.Server.Application.Abstractions;

namespace Huskety.Server.Application.Auth;

internal sealed class PasswordChangeUseCase(
    IUserRepository users,
    ISessionRepository sessions,
    IPasswordService passwords,
    ILoginThrottle throttle,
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

        var user = await users.FindByIdAsync(userId, cancellationToken);
        if (user is null || user.IsLocked)
        {
            return PasswordChangeOutcome.CurrentPasswordWrong;
        }

        var key = "password-change:" + userId.ToString("N");
        if (throttle.TryEnter(key) is not null)
        {
            return PasswordChangeOutcome.TooManyAttempts;
        }

        if (!passwords.Verify(user.PasswordHash, currentPassword))
        {
            return PasswordChangeOutcome.CurrentPasswordWrong;
        }

        throttle.Reset(key);
        user.ChangePassword(passwords.Hash(newPassword), time.GetUtcNow());
        await users.SaveAsync(cancellationToken);
        await sessions.DeleteForUserAsync(user.Id, keepSessionId, cancellationToken);
        return PasswordChangeOutcome.Changed;
    }
}
