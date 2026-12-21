using Huskety.Domain.Todos;

namespace Huskety.App.Application.Abstractions;

public interface IReminderRepository : ISyncRepository<Reminder>
{
    /// <summary>Alle Erinnerungen einer Aufgabe, auch geloeschte; nicht geloeschte zuerst, davon die zuletzt geaenderte.</summary>
    Task<IReadOnlyList<Reminder>> ListByTaskAsync(Guid taskId, CancellationToken cancellationToken);

    /// <summary>Die nicht geloeschten Erinnerungen der Aufgaben einer Liste.</summary>
    Task<IReadOnlyList<Reminder>> ListActiveByListAsync(Guid listId, CancellationToken cancellationToken);
}
