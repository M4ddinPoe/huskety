using Huskety.Domain.Accounts;
using Huskety.Server.Application.Abstractions;

namespace Huskety.Server.Application.Auth;

internal sealed class AuthenticationUseCase(
    CredentialVerifier credentials,
    IUserRepository users,
    ISessionRepository sessions,
    TimeProvider time) : IAuthenticationUseCase
{
    private static readonly TimeSpan _extendInterval = TimeSpan.FromMinutes(10);

    public async Task<AccountIdentity?> AuthenticateSessionAsync(string token, CancellationToken cancellationToken)
    {
        var session = await sessions.FindByTokenHashAsync(SessionToken.Hash(token), cancellationToken);
        var now = time.GetUtcNow();
        if (session is null || session.ExpiresAt <= now)
        {
            return null;
        }

        var user = await users.FindByIdAsync(session.UserId, cancellationToken);
        if (user is null || user.IsLocked)
        {
            return null;
        }

        if (now - session.LastUsedAt >= _extendInterval)
        {
            session.Extend(now);
            await sessions.SaveAsync(cancellationToken);
        }

        return ToIdentity(user, session.Id);
    }

    public async Task<LoginOutcomeAdmin> SignInAdminAsync(string userName, string password, CancellationToken cancellationToken)
    {
        var (user, retryAfter) = await credentials.VerifyAsync(userName, password, cancellationToken);
        return user is { Role: UserRole.Admin }
            ? new LoginOutcomeAdmin(ToIdentity(user, null), null)
            : new LoginOutcomeAdmin(null, retryAfter);
    }

    public async Task<AccountIdentity?> ValidateAdminAsync(Guid userId, string securityStamp, CancellationToken cancellationToken)
    {
        var user = await users.FindByIdAsync(userId, cancellationToken);
        var valid = user is { Role: UserRole.Admin, IsLocked: false } && user.SecurityStamp == securityStamp;
        return valid ? ToIdentity(user!, null) : null;
    }

    private static AccountIdentity ToIdentity(User user, Guid? sessionId) => new(
        user.Id,
        user.UserName,
        user.Role == UserRole.Admin,
        user.MustChangePassword,
        user.SecurityStamp,
        sessionId);
}
