using Huskety.App.Application.Account;

namespace Huskety.App.Tests.Account;

internal sealed class FakeSignOutService : ISignOutService
{
    public int Unsent { get; set; }

    public int SignOuts { get; private set; }

    public Exception? Failure { get; set; }

    public Task<int> CountUnsentAsync(CancellationToken cancellationToken) => Task.FromResult(Unsent);

    public Task SignOutAsync(CancellationToken cancellationToken)
    {
        if (Failure is not null)
        {
            return Task.FromException(Failure);
        }

        SignOuts++;
        return Task.CompletedTask;
    }
}
