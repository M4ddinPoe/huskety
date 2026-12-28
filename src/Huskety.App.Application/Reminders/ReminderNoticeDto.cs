namespace Huskety.App.Application.Reminders;

/// <summary>
/// Was die Meldung einer faelligen Erinnerung zeigt: Aufgabe und Liste. <paramref name="IsInbox"/> ist wahr fuer den Eingang;
/// dessen Namen setzt die Oberflaeche in der Sprache des Nutzers ein.
/// </summary>
public sealed record ReminderNoticeDto(Guid TaskId, Guid ListId, string Title, string ListName, bool IsInbox);
