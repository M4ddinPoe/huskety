namespace Huskety.App.Reminders;

/// <summary>Die Texte einer Erinnerungsmeldung in der Sprache der App; den Rest (Kanal, Aktionen, Symbole) baut der Kopf.</summary>
public sealed record ReminderNotification(Guid TaskId, Guid ListId, string Title, string Text, string DoneAction);
