using System.Globalization;
using System.Text;
using Huskety.Contracts;

namespace Huskety.App.Infrastructure.Sync;

/// <summary>
/// Schema-Skript fuer den Abgleich: Tabelle der ausstehenden Aenderungen, Zustand je Konto und Ausloeser,
/// die jede Aenderung eines abgeglichenen Feldes in derselben Transaktion vormerken, in der das Feld geschrieben wird.
/// Dadurch erfasst jedes Repository die Aenderungen, ohne etwas davon zu wissen. Beim Anwenden abgeholter Daten ist
/// <c>sync_gate.Suppress</c> gesetzt, damit sie nicht zurueckgesendet werden.
/// </summary>
internal static class SyncSchemaScript
{
    private const string _tables = """
        CREATE TABLE sync_pending (
            Seq INTEGER PRIMARY KEY AUTOINCREMENT,
            Kind TEXT NOT NULL,
            EntityId TEXT NOT NULL,
            Field TEXT NOT NULL,
            ChangeId TEXT NULL,
            UNIQUE (Kind, EntityId, Field)
        );
        CREATE TABLE sync_state (
            Key TEXT NOT NULL PRIMARY KEY,
            Cursor INTEGER NOT NULL,
            LastSyncAt INTEGER NULL
        );
        CREATE TABLE sync_gate (Suppress INTEGER NOT NULL);
        INSERT INTO sync_gate (Suppress) VALUES (0);

        """;

    private const string _active = "(SELECT Suppress FROM sync_gate) = 0";

    public static string Sql { get; } = Build();

    /// <summary>Merkt alle vorhandenen Eintraege zum Senden vor (nach dem Abmelden fuer das naechste Konto).</summary>
    public static string RequeueSql { get; } =
        string.Concat(SyncField.All.GroupBy(field => field.Table).Select(table => QueueExisting(table.ToList())));

    private static string Build()
    {
        var sql = new StringBuilder(_tables);
        foreach (var table in SyncField.All.GroupBy(field => field.Table))
        {
            var fields = table.ToList();
            sql.Append(InsertTrigger(fields));
            foreach (var field in fields)
            {
                sql.Append(UpdateTrigger(field));
            }

            sql.Append(PurgeTrigger(fields[0]));
            sql.Append(QueueExisting(fields));
        }

        return sql.ToString();
    }

    /// <summary>
    /// Merkt das Feld vor. Ist es schon vorgemerkt, bekommt es eine neue <c>ChangeId</c> (NULL = noch keine vergeben): Es ist eine neue
    /// Aenderung, und eine Bestaetigung der alten darf sie nicht entfernen. Kein <c>INSERT OR REPLACE</c>: Die Konfliktregel der
    /// ausloesenden Anweisung (Upsert) ueberschreibt die im Ausloeser.
    /// </summary>
    private static string Queue(string kind, string field) =>
        string.Create(
            CultureInfo.InvariantCulture,
            $"INSERT INTO sync_pending (Kind, EntityId, Field) VALUES ('{kind}', NEW.Id, '{field}') ON CONFLICT (Kind, EntityId, Field) DO UPDATE SET ChangeId = NULL;");

    private static string InsertTrigger(List<SyncField> fields)
    {
        var first = fields[0];
        var body = string.Join("\n    ", fields.Select(field => Queue(field.Kind, field.Name)));
        return $"CREATE TRIGGER sync_{first.Table}_insert AFTER INSERT ON {first.Table} WHEN {_active} BEGIN\n    {body}\nEND;\n";
    }

    private static string UpdateTrigger(SyncField field) =>
        $"CREATE TRIGGER sync_{field.Table}_{field.Column}_update AFTER UPDATE ON {field.Table} "
        + $"WHEN {_active} AND (NEW.{field.Column} IS NOT OLD.{field.Column} OR NEW.{field.Column}UpdatedAt IS NOT OLD.{field.Column}UpdatedAt) "
        + $"BEGIN\n    {Queue(field.Kind, field.Name)}\nEND;\n";

    /// <summary>Endgueltiges Loeschen (Titel wird leer, Eintrag ist im Papierkorb) wird als Kommando <c>purged</c> vorgemerkt.</summary>
    private static string PurgeTrigger(SyncField first) =>
        first.Kind == SyncKinds.Folder
            ? string.Empty
            : $"CREATE TRIGGER sync_{first.Table}_purge AFTER UPDATE OF Title ON {first.Table} "
            + $"WHEN {_active} AND NEW.Deleted = 1 AND NEW.Title = '' AND OLD.Title <> '' "
            + $"BEGIN\n    {Queue(first.Kind, SyncKinds.PurgedField)}\nEND;\n";

    /// <summary>Bestehende Daten aus der Zeit vor dem Abgleich gelten als ausstehend und werden beim ersten Abgleich gesendet.</summary>
    private static string QueueExisting(List<SyncField> fields) =>
        string.Concat(fields.Select(field =>
            $"INSERT OR IGNORE INTO sync_pending (Kind, EntityId, Field) SELECT '{field.Kind}', Id, '{field.Name}' FROM {field.Table};\n"));
}
