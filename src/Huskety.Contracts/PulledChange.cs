using System.Text.Json;

namespace Huskety.Contracts;

/// <summary>
/// Der gespeicherte Wert eines Feldes mit Zeitpunkt und Geraet der letzten Aenderung. Endgueltig entfernte Eintraege kommen
/// als Feld <c>purged</c> mit Wert <c>true</c>.
/// </summary>
public sealed record PulledChange(string Kind, Guid Id, string Field, JsonElement Value, DateTimeOffset ChangedAt, string Device);
