namespace Huskety.App.Application.Today;

/// <summary>
/// Eine heute faellige oder ueberfaellige Aufgabe samt Name, Farbe und Symbol ihrer Liste.
/// <paramref name="ListIsInbox"/> ist wahr fuer den Eingang; die Oberflaeche setzt dann den uebersetzten Namen ein.
/// </summary>
public sealed record TodayTaskDto(
    Guid Id,
    string Title,
    Guid ListId,
    string ListName,
    bool ListIsInbox,
    string ListColor,
    string ListIcon,
    DateOnly DueDate,
    TimeOnly? DueTime,
    bool IsOverdue,
    bool HasNote = false);
