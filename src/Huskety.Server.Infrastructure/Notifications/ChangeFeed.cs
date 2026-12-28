using Huskety.Server.Application.Abstractions;

namespace Huskety.Server.Infrastructure.Notifications;

/// <summary>Verteilt die Meldungen von <see cref="PostgresChangeListener"/> an die Abonnenten des jeweiligen Kontos.</summary>
internal sealed class ChangeFeed : IChangeFeed
{
    private readonly Lock _lock = new();
    private readonly Dictionary<Guid, List<ChangeSubscription>> _subscriptions = [];
    private volatile bool _listening;

    public IChangeSubscription Subscribe(Guid ownerId)
    {
        var subscription = new ChangeSubscription(ownerId, Remove);
        lock (_lock)
        {
            if (!_subscriptions.TryGetValue(ownerId, out var list))
            {
                list = [];
                _subscriptions[ownerId] = list;
            }

            list.Add(subscription);
        }

        return subscription;
    }

    /// <summary>Meldet den Abonnenten des Kontos die neue hoechste Nummer; andere Konten erfahren nichts davon.</summary>
    public void Publish(Guid ownerId, long number)
    {
        foreach (var subscription in SubscriptionsOf(ownerId))
        {
            subscription.Offer(number);
        }
    }

    /// <summary>Wahr, solange die Meldungen der Datenbank ankommen.</summary>
    public bool IsListening => _listening;

    /// <summary>Die Meldungen kommen (wieder) an. Wer sich vorher angemeldet hat, kann welche verpasst haben und beginnt neu.</summary>
    public void Listening()
    {
        EndAll();
        _listening = true;
    }

    /// <summary>Die Meldungen kommen nicht mehr an: Alle Abonnenten beginnen neu, sobald sie sich wieder anmelden.</summary>
    public void Interrupted()
    {
        _listening = false;
        EndAll();
    }

    private void EndAll()
    {
        List<ChangeSubscription> all;
        lock (_lock)
        {
            all = _subscriptions.Values.SelectMany(list => list).ToList();
            _subscriptions.Clear();
        }

        foreach (var subscription in all)
        {
            subscription.End();
        }
    }

    private List<ChangeSubscription> SubscriptionsOf(Guid ownerId)
    {
        lock (_lock)
        {
            return _subscriptions.TryGetValue(ownerId, out var list) ? [.. list] : [];
        }
    }

    private void Remove(ChangeSubscription subscription)
    {
        lock (_lock)
        {
            if (_subscriptions.TryGetValue(subscription.OwnerId, out var list) && list.Remove(subscription) && list.Count == 0)
            {
                _subscriptions.Remove(subscription.OwnerId);
            }
        }
    }
}
