using System.Runtime.CompilerServices;
using Huskety.Server.Application.Abstractions;
using Huskety.Server.Application.Todos;

namespace Huskety.Server.Application.Sync;

internal sealed class ChangeEventsUseCase(IChangeFeed feed, IChangeCounter counter) : IChangeEventsUseCase
{
    public async IAsyncEnumerable<long> WatchAsync(Actor actor, [EnumeratorCancellation] CancellationToken cancellationToken)
    {
        // Erst abonnieren, dann den Stand lesen: Eine Aenderung dazwischen kommt so ueber das Abonnement.
        using var subscription = feed.Subscribe(actor.UserId);
        var last = await counter.LatestAsync(actor.UserId, cancellationToken);
        yield return last;
        await foreach (var number in subscription.ReadAllAsync(cancellationToken))
        {
            if (number > last)
            {
                last = number;
                yield return number;
            }
        }
    }
}
