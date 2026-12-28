namespace Huskety.App.Infrastructure.Sync;

/// <summary>
/// Schema-Skript fuer die Liste "Nicht abgeglichen": Vom Server abgelehnte Aenderungen bleiben mit Grund dauerhaft gespeichert,
/// bis der Nutzer sie erneut sendet oder verwirft. <c>Discarded = 1</c> merkt vor, dass der Serverstand des Feldes noch geholt
/// werden muss; das ueberlebt einen Abbruch oder Neustart der App.
/// </summary>
internal static class RejectedSchemaScript
{
    public const string Sql = """
        CREATE TABLE sync_rejected (
            Kind TEXT NOT NULL,
            EntityId TEXT NOT NULL,
            Field TEXT NOT NULL,
            Reason TEXT NOT NULL,
            Discarded INTEGER NOT NULL DEFAULT 0,
            PRIMARY KEY (Kind, EntityId, Field)
        );
        """;
}
