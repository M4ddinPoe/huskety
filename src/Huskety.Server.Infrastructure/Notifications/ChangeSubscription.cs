using System.Threading.Channels;
using Huskety.Server.Application.Abstractions;

namespace Huskety.Server.Infrastructure.Notifications;

/// <summary>Haelt nur die neueste Nummer: Wer langsam liest, bekommt den letzten Stand, keinen Rueckstau.</summary>
internal sealed class ChangeSubscription(Guid ownerId, Action<ChangeSubscription> remove) : IChangeSubscription
{
    private readonly Channel<long> _numbers = Channel.CreateBounded<long>(
        new BoundedChannelOptions(1) { FullMode = BoundedChannelFullMode.DropOldest, SingleReader = true });

    public Guid OwnerId { get; } = ownerId;

    public IAsyncEnumerable<long> ReadAllAsync(CancellationToken cancellationToken) => _numbers.Reader.ReadAllAsync(cancellationToken);

    public void Offer(long number) => _numbers.Writer.TryWrite(number);

    /// <summary>Beendet die Folge: Meldungen koennen verloren sein, der Abonnent beginnt neu.</summary>
    public void End() => _numbers.Writer.TryComplete();

    public void Dispose()
    {
        remove(this);
        End();
    }
}
