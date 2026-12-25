using Huskety.Domain.Accounts;
using Huskety.Server.Application.Abstractions;

namespace Huskety.Server.Application.Accounts;

internal sealed class AccountAdminUseCase(
    IUserRepository users,
    ISessionRepository sessions,
    IPasswordService passwords,
    IAccountTransaction transaction,
    IAccountDataEraser eraser,
    TimeProvider time) : IAccountAdminUseCase
{
    public async Task<IReadOnlyList<AccountSummary>> ListAsync(CancellationToken cancellationToken)
    {
        var all = await users.ListAsync(cancellationToken);
        return [.. all.Select(user => new AccountSummary(
            user.Id, user.UserName, user.Role, user.IsLocked, user.MustChangePassword, user.CreatedAt))];
    }

    public async Task<AccountResult> CreateAsync(string userName, CancellationToken cancellationToken)
    {
        if (!AccountRules.IsValidUserName(userName))
        {
            return new AccountResult(AccountOutcome.InvalidUserName);
        }

        var password = OneTimePassword.Generate();
        var user = User.Create(userName, passwords.Hash(password), UserRole.User, time.GetUtcNow(), mustChangePassword: true);
        return await users.TryAddAsync(user, cancellationToken)
            ? new AccountResult(AccountOutcome.Done, password)
            : new AccountResult(AccountOutcome.NameTaken);
    }

    public Task<AccountOutcome> LockAsync(Guid actorId, Guid targetId, CancellationToken cancellationToken) =>
        ChangeAsync(actorId, targetId, user => user.Lock(time.GetUtcNow()), cancellationToken);

    public Task<AccountOutcome> UnlockAsync(Guid targetId, CancellationToken cancellationToken) =>
        ChangeAsync(null, targetId, user => user.Unlock(time.GetUtcNow()), cancellationToken);

    public async Task<AccountResult> ResetPasswordAsync(Guid targetId, CancellationToken cancellationToken)
    {
        var password = OneTimePassword.Generate();
        var hash = passwords.Hash(password);
        var outcome = await ChangeAsync(null, targetId, user => user.ResetPassword(hash, time.GetUtcNow()), cancellationToken);
        return outcome == AccountOutcome.Done ? new AccountResult(outcome, password) : new AccountResult(outcome);
    }

    public Task<AccountOutcome> SetRoleAsync(Guid actorId, Guid targetId, UserRole role, CancellationToken cancellationToken) =>
        ChangeAsync(role == UserRole.User ? actorId : null, targetId, user => user.ChangeRole(role, time.GetUtcNow()), cancellationToken);

    public Task<AccountOutcome> DeleteAsync(Guid actorId, Guid targetId, string confirmation, CancellationToken cancellationToken) =>
        RunOnUserAsync(actorId, targetId, user => EraseAsync(user, confirmation, cancellationToken), cancellationToken);

    /// <summary>Aendert das Konto und beendet danach alle seine Sitzungen.</summary>
    private Task<AccountOutcome> ChangeAsync(Guid? guardedActor, Guid targetId, Action<User> change, CancellationToken cancellationToken) =>
        RunOnUserAsync(guardedActor, targetId, async user =>
        {
            change(user);
            await users.SaveAsync(cancellationToken);
            await sessions.DeleteForUserAsync(user.Id, null, cancellationToken);
            return AccountOutcome.Done;
        }, cancellationToken);

    private async Task<AccountOutcome> EraseAsync(User user, string confirmation, CancellationToken cancellationToken)
    {
        if (User.Normalize(confirmation ?? string.Empty) != user.NormalizedUserName)
        {
            return AccountOutcome.ConfirmationMismatch;
        }

        await eraser.EraseAsync(user.Id, cancellationToken);
        return AccountOutcome.Done;
    }

    /// <param name="guardedActor">Ist gesetzt, wenn die Aktion Admin-Zugang beendet: Selbstschutz und letzter Admin.</param>
    private Task<AccountOutcome> RunOnUserAsync(
        Guid? guardedActor,
        Guid targetId,
        Func<User, Task<AccountOutcome>> action,
        CancellationToken cancellationToken) =>
        transaction.RunAsync(async () =>
        {
            var user = await users.FindByIdAsync(targetId, cancellationToken);
            if (user is null)
            {
                return AccountOutcome.NotFound;
            }

            if (guardedActor is { } actor && await GuardAsync(actor, user, cancellationToken) is { } blocked)
            {
                return blocked;
            }

            return await action(user);
        }, cancellationToken);

    private async Task<AccountOutcome?> GuardAsync(Guid actorId, User target, CancellationToken cancellationToken)
    {
        if (actorId == target.Id)
        {
            return AccountOutcome.OwnAccount;
        }

        var isLastAdmin = target.Role == UserRole.Admin
            && !target.IsLocked
            && await users.CountActiveAdminsAsync(cancellationToken) <= 1;
        return isLastAdmin ? AccountOutcome.LastAdmin : null;
    }
}
