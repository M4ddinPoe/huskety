namespace Huskety.App.Application.Sync;

/// <summary>Eine vom Server abgelehnte Aenderung. <paramref name="Field"/> ist der Feldname der API, <paramref name="Reason"/> der Schluessel des Servers.</summary>
public sealed record SyncRejection(string Kind, Guid Id, string Field, string Reason);
