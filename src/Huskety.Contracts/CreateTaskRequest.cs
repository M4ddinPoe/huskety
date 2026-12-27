namespace Huskety.Contracts;

/// <summary>Neue Aufgabe. Ohne <c>Id</c> erzeugt der Server eine UUIDv7, ohne <c>ListId</c> liegt sie im Eingang.</summary>
public sealed record CreateTaskRequest(
    Guid? Id,
    Guid? ListId,
    string? Title,
    string? Note,
    string? DueDate,
    string? DueTime,
    string? ReminderAt,
    bool? Completed,
    long? SortOrder);
