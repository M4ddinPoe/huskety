namespace Huskety.Server.Application.Reminders;

/// <summary>Die Teile der ntfy-Anbindung, die fuer eine Erinnerung gebraucht werden. Das Token ist verschluesselt.</summary>
public sealed record ReminderNtfy(string? ServerUrl, string Topic, string? ProtectedToken, bool HideTitle);
