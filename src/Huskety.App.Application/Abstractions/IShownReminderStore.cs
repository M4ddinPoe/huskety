using Huskety.App.Application.Reminders;

namespace Huskety.App.Application.Abstractions;

/// <summary>
/// Merkt sich je Geraet, welche Erinnerungen schon gemeldet wurden (Desktop, US-502a). Liegt nur lokal und wird nicht abgeglichen.
/// </summary>
public interface IShownReminderStore
{
    /// <summary>Welche der <paramref name="reminders"/> schon gemeldet wurden.</summary>
    Task<IReadOnlySet<ShownReminder>> FindAsync(IReadOnlyCollection<ShownReminder> reminders, CancellationToken cancellationToken);

    /// <summary>Merkt die <paramref name="reminders"/> als gemeldet zum Zeitpunkt <paramref name="shownAt"/>.</summary>
    Task AddAsync(IReadOnlyCollection<ShownReminder> reminders, DateTimeOffset shownAt, CancellationToken cancellationToken);

    /// <summary>Entfernt alles, was vor <paramref name="cutoff"/> gemeldet wurde.</summary>
    Task RemoveShownBeforeAsync(DateTimeOffset cutoff, CancellationToken cancellationToken);
}
