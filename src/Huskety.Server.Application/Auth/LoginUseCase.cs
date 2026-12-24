using Huskety.Domain.Accounts;
using Huskety.Server.Application.Abstractions;

namespace Huskety.Server.Application.Auth;

internal sealed class LoginUseCase(
    IUserRepository users,
    ISessionRepository sessions,
    IPasswordService passwords,
    TimeProvider time) : ILoginUseCase
{
    public async Task<LoginResult?> LoginAsync(string userName, string password, CancellationToken cancellationToken)
    {
        var user = await users.FindByNormalizedUserNameAsync(User.Normalize(userName), cancellationToken);
        var passwordMatches = passwords.Verify(user?.PasswordHash, password);
        if (user is null || !passwordMatches)
        {
            return null;
        }

        var token = SessionToken.Generate();
        var session = Session.Start(user.Id, token.Hash, time.GetUtcNow());
        await sessions.AddAsync(session, cancellationToken);
        return new LoginResult(token.Value, session.ExpiresAt);
    }
}
