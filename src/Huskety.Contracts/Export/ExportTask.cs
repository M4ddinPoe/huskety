namespace Huskety.Contracts.Export;

/// <summary>
/// Eine Aufgabe im Export. <c>ListId</c> verweist immer auf eine Liste desselben Exports (Aufgaben im Eingang auf den Eingang).
/// Faelligkeit <c>YYYY-MM-DD</c> und <c>HH:mm</c>, Erinnerung <c>YYYY-MM-DDTHH:mm</c> (lokale Zeit ohne Zeitzone).
/// <c>CompletedAt</c> ist der Erledigt-Zeitpunkt, nur bei erledigten Aufgaben gesetzt. Zeitpunkte in UTC.
/// </summary>
public sealed record ExportTask(
    Guid Id,
    Guid ListId,
    string Title,
    string? Note,
    string? DueDate,
    string? DueTime,
    string? ReminderAt,
    bool Completed,
    DateTime? CompletedAt,
    long SortOrder,
    DateTime CreatedAt,
    DateTime UpdatedAt);
