namespace Huskety.App.Application.Tasks;

/// <summary>
/// Eine Aufgabe fuer die Oberflaeche. <paramref name="HasNote"/> ist wahr, wenn sie eine nicht leere Notiz hat.
/// Faelligkeit ist ein Tag mit freiwilliger Uhrzeit (Wanduhrzeit ohne Zeitzone); <paramref name="IsOverdue"/> gilt zur Ladezeit.
/// <paramref name="CreatedOn"/> ist der lokale Kalendertag, an dem die Aufgabe angelegt wurde.
/// </summary>
public sealed record TaskDto(
    Guid Id,
    string Title,
    bool Completed,
    bool HasNote = false,
    DateOnly? DueDate = null,
    TimeOnly? DueTime = null,
    bool IsOverdue = false,
    DateOnly? CreatedOn = null);
