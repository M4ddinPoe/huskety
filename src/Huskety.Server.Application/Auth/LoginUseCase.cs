using Huskety.Domain.Accounts;
using Huskety.Server.Application.Abstractions;

namespace Huskety.Server.Application.Auth;

internal sealed class LoginUseCase(
    IUserRepository users,
    ISessionRepository sessions,
    IPasswordService passwords,
    ILoginThrottle throttle,
    TimeProvider time) : ILoginUseCase
{
    public async Task<LoginOutcome> LoginAsync(string userName, string password, CancellationToken cancellationToken)
    {
        // Solche Namen kann kein Konto haben. Sie sollen auch keinen Platz in der Drosselung belegen.
        if (!AccountRules.IsValidUserName(userName))
        {
            return LoginOutcome.Rejected;
        }

        var account = User.Normalize(userName);
        var user = await users.FindByNormalizedUserNameAsync(account, cancellationToken);
        if (throttle.TryEnter(account) is { } retryAfter)
        {
            return LoginOutcome.Locked(retryAfter);
        }

        var passwordMatches = passwords.Verify(user?.PasswordHash, password);
        if (user is null || !passwordMatches)
        {
            return LoginOutcome.Rejected;
        }

        throttle.Reset(account);

        var token = SessionToken.Generate();
        var session = Session.Start(user.Id, token.Hash, time.GetUtcNow());
        await sessions.AddAsync(session, cancellationToken);
        return LoginOutcome.Success(new LoginResult(token.Value, session.ExpiresAt));
    }
}
