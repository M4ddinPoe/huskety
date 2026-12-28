namespace Huskety.App.Infrastructure.Persistence;

/// <summary>
/// Schema-Skript fuer die gemeldeten Erinnerungen am Desktop (US-502a). Nur lokal, ohne Abgleich: Jedes Geraet meldet eine
/// Erinnerung einmal. <c>LocalAt</c> ist die Wanduhrzeit der Erinnerung ("yyyy-MM-ddTHH:mm:ss"), <c>ShownAt</c> der Zeitpunkt
/// der Meldung in UTC-Ticks; danach wird aufgeraeumt.
/// </summary>
internal static class ShownRemindersScript
{
    public const string Sql = """
        CREATE TABLE shown_reminders (
            TaskId TEXT NOT NULL,
            LocalAt TEXT NOT NULL,
            ShownAt INTEGER NOT NULL,
            PRIMARY KEY (TaskId, LocalAt)
        );
        CREATE INDEX IX_shown_reminders_ShownAt ON shown_reminders (ShownAt);
        """;
}
