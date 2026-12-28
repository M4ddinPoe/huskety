using System.Globalization;
using Huskety.Domain.Todos;

namespace Huskety.App.Infrastructure.Persistence;

/// <summary>
/// US-406 (Vorbereitung): Notiz und Erinnerung werden Felder der Aufgabe (je eine, wie auf dem Server).
/// Die Erinnerung ist immer ein fester Zeitpunkt (Text "yyyy-MM-ddTHH:mm:ss"); eine relative Erinnerung wird einmalig
/// ausgerechnet (Faelligkeit minus Minuten, ohne Uhrzeit gilt <see cref="DueDefaults.TimeWithoutClock"/>).
/// Je abgleichbarem Feld kommt die Geraete-ID des Schreibers dazu (NULL = dieses Geraet).
/// <para>
/// Ableitung je Aufgabe: Gibt es aktive Eintraege, gewinnen sie. Mehrere aktive Notizen werden in Erstellungsreihenfolge
/// mit einer Leerzeile verbunden; bei mehreren aktiven Erinnerungen bleibt die naechste zukuenftige, sonst die zuletzt faellige.
/// Der Zeitstempel ist dann der neueste der aktiven Eintraege. Gibt es nur geloeschte Eintraege, bleibt das Feld leer
/// und traegt den Loeschzeitpunkt des zuletzt geloeschten, damit die Loeschung beim Abgleich die neueste Aenderung bleibt.
/// Ohne Eintraege gilt die Erstellzeit der Aufgabe.
/// </para>
/// </summary>
internal static class TaskFieldsScript
{
    public static string Sql { get; } = Build(DueDefaults.TimeWithoutClock.ToString("HH:mm:ss", CultureInfo.InvariantCulture));

    private static string Build(string defaultTime) => $"""
        ALTER TABLE TodoTasks ADD COLUMN Note TEXT NOT NULL DEFAULT '';
        ALTER TABLE TodoTasks ADD COLUMN NoteUpdatedAt INTEGER NOT NULL DEFAULT 0;
        ALTER TABLE TodoTasks ADD COLUMN ReminderAt TEXT NULL;
        ALTER TABLE TodoTasks ADD COLUMN ReminderAtUpdatedAt INTEGER NOT NULL DEFAULT 0;
        UPDATE TodoTasks SET
            Note = COALESCE((SELECT group_concat(Text, char(10) || char(10)) FROM
                (SELECT n.Text FROM Notes n WHERE n.TaskId = TodoTasks.Id AND n.Deleted = 0 AND n.Text <> ''
                    ORDER BY n.CreatedAt, n.Id)), ''),
            NoteUpdatedAt = COALESCE(
                (SELECT MAX(MAX(n.TextUpdatedAt, n.DeletedUpdatedAt)) FROM Notes n WHERE n.TaskId = TodoTasks.Id AND n.Deleted = 0),
                (SELECT MAX(n.DeletedUpdatedAt) FROM Notes n WHERE n.TaskId = TodoTasks.Id AND n.Deleted <> 0),
                CreatedAt);
        UPDATE TodoTasks SET
            ReminderAt = (SELECT m.Moment FROM
                (SELECT CASE
                        WHEN r.TriggerMinutesBefore IS NOT NULL THEN
                            CASE WHEN TodoTasks.DueDate IS NULL THEN NULL ELSE
                                strftime('%Y-%m-%dT%H:%M:%S', TodoTasks.DueDate || ' ' || COALESCE(TodoTasks.DueTime, '{defaultTime}'),
                                    '-' || r.TriggerMinutesBefore || ' minutes') END
                        WHEN r.TriggerDate IS NOT NULL AND r.TriggerTime IS NOT NULL THEN r.TriggerDate || 'T' || r.TriggerTime
                        ELSE NULL END AS Moment
                    FROM Reminders r WHERE r.TaskId = TodoTasks.Id AND r.Deleted = 0) m
                WHERE m.Moment IS NOT NULL
                ORDER BY m.Moment < strftime('%Y-%m-%dT%H:%M:%S', 'now'),
                    CASE WHEN m.Moment >= strftime('%Y-%m-%dT%H:%M:%S', 'now') THEN m.Moment END ASC,
                    m.Moment DESC
                LIMIT 1),
            ReminderAtUpdatedAt = COALESCE(
                (SELECT MAX(MAX(r.TriggerUpdatedAt, r.DeletedUpdatedAt)) FROM Reminders r WHERE r.TaskId = TodoTasks.Id AND r.Deleted = 0),
                (SELECT MAX(r.DeletedUpdatedAt) FROM Reminders r WHERE r.TaskId = TodoTasks.Id AND r.Deleted <> 0),
                CreatedAt);
        DROP TABLE Notes;
        DROP TABLE Reminders;
        ALTER TABLE Folders ADD COLUMN TitleDeviceId TEXT NULL;
        ALTER TABLE Folders ADD COLUMN SortOrderDeviceId TEXT NULL;
        ALTER TABLE Folders ADD COLUMN CollapsedDeviceId TEXT NULL;
        ALTER TABLE Folders ADD COLUMN DeletedDeviceId TEXT NULL;
        ALTER TABLE TodoLists ADD COLUMN TitleDeviceId TEXT NULL;
        ALTER TABLE TodoLists ADD COLUMN SortOrderDeviceId TEXT NULL;
        ALTER TABLE TodoLists ADD COLUMN DeletedDeviceId TEXT NULL;
        ALTER TABLE TodoLists ADD COLUMN ColorDeviceId TEXT NULL;
        ALTER TABLE TodoLists ADD COLUMN IconDeviceId TEXT NULL;
        ALTER TABLE TodoLists ADD COLUMN FolderIdDeviceId TEXT NULL;
        ALTER TABLE TodoLists ADD COLUMN SortDeviceId TEXT NULL;
        ALTER TABLE TodoTasks ADD COLUMN ListIdDeviceId TEXT NULL;
        ALTER TABLE TodoTasks ADD COLUMN TitleDeviceId TEXT NULL;
        ALTER TABLE TodoTasks ADD COLUMN DueDateDeviceId TEXT NULL;
        ALTER TABLE TodoTasks ADD COLUMN DueTimeDeviceId TEXT NULL;
        ALTER TABLE TodoTasks ADD COLUMN CompletedDeviceId TEXT NULL;
        ALTER TABLE TodoTasks ADD COLUMN SortOrderDeviceId TEXT NULL;
        ALTER TABLE TodoTasks ADD COLUMN DeletedDeviceId TEXT NULL;
        ALTER TABLE TodoTasks ADD COLUMN NoteDeviceId TEXT NULL;
        ALTER TABLE TodoTasks ADD COLUMN ReminderAtDeviceId TEXT NULL;
        """;
}
