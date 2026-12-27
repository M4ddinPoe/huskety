using System.Text.Json;

namespace Huskety.Contracts;

/// <summary>
/// Eine Aenderung eines Feldes: Eintragsart (<c>folder</c>, <c>list</c>, <c>task</c>), Eintrag, Feld, Wert (JSON) und Zeitpunkt.
/// <c>ChangeId</c> ist die eigene Kennung der Aenderung, mit der der Server Wiederholungen erkennt.
/// </summary>
public sealed record SyncChange(Guid ChangeId, string Kind, Guid Id, string Field, JsonElement Value, DateTimeOffset ChangedAt);
