namespace Huskety.Contracts;

/// <summary>Eine Aufgabe. <c>ListId</c> leer heisst: Eingang. Datum <c>YYYY-MM-DD</c>, Uhrzeit <c>HH:mm</c>, Erinnerung <c>YYYY-MM-DDTHH:mm</c> (lokale Zeit).</summary>
public sealed record TaskResponse(
    Guid Id,
    Guid? ListId,
    string Title,
    string? Note,
    string? DueDate,
    string? DueTime,
    string? ReminderAt,
    bool Completed,
    long SortOrder,
    DateTimeOffset CreatedAt,
    DateTimeOffset UpdatedAt);
