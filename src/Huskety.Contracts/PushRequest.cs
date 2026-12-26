namespace Huskety.Contracts;

/// <summary>Bis zu 500 Aenderungen eines Geraets. <c>DeviceId</c> ist die UUIDv7 des Geraets und entscheidet bei gleichem Zeitstempel.</summary>
public sealed record PushRequest(string DeviceId, IReadOnlyList<SyncChange> Changes);
