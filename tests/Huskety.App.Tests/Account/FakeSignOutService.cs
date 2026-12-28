using Huskety.App.Application.Account;

namespace Huskety.App.Tests.Account;

internal sealed class FakeSignOutService : ISignOutService
{
    public int Unsent { get; set; }

    public int SignOuts { get; private set; }

    public Exception? Failure { get; set; }

    /// <summary>Haelt das Abmelden an, bis die Aufgabe abgeschlossen wird (fuer Tests paralleler Klicks).</summary>
    public Task Hold { get; set; } = Task.CompletedTask;

    public Task<int> CountUnsentAsync(CancellationToken cancellationToken) => Task.FromResult(Unsent);

    public async Task SignOutAsync(CancellationToken cancellationToken)
    {
        SignOuts++;
        await Hold;
        if (Failure is not null)
        {
            throw Failure;
        }
    }
}
