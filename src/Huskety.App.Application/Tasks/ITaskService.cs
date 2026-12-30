using Huskety.Domain.Sync;

namespace Huskety.App.Application.Tasks;

/// <summary>Aufgaben einer Liste anlegen, abhaken, umbenennen und loeschen. Alles wird zuerst lokal gespeichert.</summary>
public interface ITaskService
{
    /// <summary>Hoechstlaenge eines Aufgabentitels, wie auf dem Server.</summary>
    public const int MaxTitleLength = FieldLimits.Title;

    Task<IReadOnlyList<TaskDto>> GetTasksAsync(Guid listId, CancellationToken cancellationToken);

    Task<TaskDto> AddAsync(Guid listId, string title, CancellationToken cancellationToken);

    Task RenameAsync(Guid id, string title, CancellationToken cancellationToken);

    Task SetCompletedAsync(Guid id, bool completed, CancellationToken cancellationToken);

    Task DeleteAsync(Guid id, CancellationToken cancellationToken);

    /// <summary>Verschiebt eine Aufgabe ans Ende einer anderen Liste, auch vom oder zum Eingang.</summary>
    Task MoveAsync(Guid id, Guid targetListId, CancellationToken cancellationToken);

    /// <summary>Ob die Liste nach Datum statt in eigener Reihenfolge angezeigt wird.</summary>
    Task<bool> GetSortByDateAsync(Guid listId, CancellationToken cancellationToken);

    /// <summary>
    /// Schaltet die Liste zwischen Datum und eigener Reihenfolge um. Die eigene Reihenfolge der Aufgaben
    /// bleibt dabei unveraendert und gilt beim Zurueckschalten wieder.
    /// </summary>
    Task SetSortByDateAsync(Guid listId, bool byDate, CancellationToken cancellationToken);

    /// <summary>Ob der Bereich der erledigten Aufgaben dieser Liste aufgeklappt ist (Standard: eingeklappt).</summary>
    Task<bool> GetCompletedExpandedAsync(Guid listId, CancellationToken cancellationToken);

    /// <summary>Merkt je Liste, ob der Bereich der erledigten Aufgaben aufgeklappt ist.</summary>
    Task SetCompletedExpandedAsync(Guid listId, bool expanded, CancellationToken cancellationToken);

    /// <summary>Setzt eine Aufgabe in der eigenen Reihenfolge an die Stelle <paramref name="newIndex"/> (0-basiert) unter den Aufgaben der Liste.</summary>
    Task ReorderAsync(Guid id, int newIndex, CancellationToken cancellationToken);

    /// <summary>
    /// Setzt die Faelligkeit: Tag mit freiwilliger Uhrzeit; ohne Tag entfaellt die Faelligkeit.
    /// Eine Uhrzeit ohne Tag ist ungueltig (<see cref="ArgumentException"/>). Liefert den gespeicherten Stand.
    /// </summary>
    Task<DueDto> SetDueAsync(Guid id, DateOnly? day, TimeOnly? clock, CancellationToken cancellationToken);
}
