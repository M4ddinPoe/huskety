namespace Huskety.App.Application.Reminders;

/// <summary>Wie weit die Plattformen verpasste Erinnerungen nachholen (siehe "Erinnerungen" in docs/festlegungen.md).</summary>
public static class MissedReminderWindows
{
    /// <summary>Android holt nach einem Neustart die letzten 24 Stunden nach.</summary>
    public static readonly TimeSpan Android = TimeSpan.FromHours(24);

    /// <summary>Desktop zeigt beim naechsten Start die verpassten Erinnerungen der letzten 7 Tage.</summary>
    public static readonly TimeSpan Desktop = TimeSpan.FromDays(7);
}
