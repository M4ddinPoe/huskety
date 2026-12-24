using Huskety.Server.Application.Abstractions;

namespace Huskety.Server.Tests;

/// <summary>Transaktion und Eraser fuer Tests: fuehrt direkt aus und loescht Konto samt Sitzungen aus den Fakes.</summary>
internal sealed class FakeAccountStorage(FakeUserRepository users, FakeSessionRepository sessions)
    : IAccountTransaction, IAccountDataEraser
{
    public Task<T> RunAsync<T>(Func<Task<T>> work, CancellationToken cancellationToken) => work();

    public Task EraseAsync(Guid userId, CancellationToken cancellationToken)
    {
        sessions.Sessions.RemoveAll(session => session.UserId == userId);
        users.Users.RemoveAll(user => user.Id == userId);
        return Task.CompletedTask;
    }
}
