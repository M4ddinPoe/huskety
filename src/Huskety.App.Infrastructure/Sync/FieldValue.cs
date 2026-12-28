using System.Text.Json;

namespace Huskety.App.Infrastructure.Sync;

/// <summary>Der Wert eines Feldes mit dem Zeitpunkt seiner letzten Aenderung.</summary>
internal sealed record FieldValue(JsonElement Value, DateTimeOffset At);
