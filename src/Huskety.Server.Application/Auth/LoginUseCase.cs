using Huskety.Domain.Accounts;
using Huskety.Server.Application.Abstractions;

namespace Huskety.Server.Application.Auth;

internal sealed class LoginUseCase(
    CredentialVerifier credentials,
    ISessionRepository sessions,
    TimeProvider time) : ILoginUseCase
{
    public async Task<LoginOutcome> LoginAsync(
        string userName, string password, string? deviceName, CancellationToken cancellationToken)
    {
        var (user, retryAfter) = await credentials.VerifyAsync(userName, password, cancellationToken);
        if (retryAfter is { } wait)
        {
            return LoginOutcome.Locked(wait);
        }

        if (user is null)
        {
            return LoginOutcome.Rejected;
        }

        var token = SessionToken.Generate();
        var session = Session.Start(user.Id, token.Hash, time.GetUtcNow(), deviceName);
        await sessions.AddAsync(session, cancellationToken);
        return LoginOutcome.Success(new LoginResult(token.Value, session.ExpiresAt, user.MustChangePassword));
    }
}
