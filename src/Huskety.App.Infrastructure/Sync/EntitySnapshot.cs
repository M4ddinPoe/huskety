namespace Huskety.App.Infrastructure.Sync;

/// <summary>Der Stand eines Eintrags zum Senden: alle abgleichbaren Felder, ob er endgueltig geloescht ist und ob er der Eingang ist (nie gesendet).</summary>
internal sealed record EntitySnapshot(bool IsPurged, bool IsInbox, IReadOnlyDictionary<string, FieldValue> Fields);
