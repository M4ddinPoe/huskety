namespace Huskety.Server.Application.Abstractions;

/// <summary>Ein Eintrag (<c>StoredFolder</c>, <c>StoredList</c>, <c>StoredTask</c>) oder eine <c>Tombstone</c> mit ihrer Aenderungsnummer.
/// <c>Item</c> ist <c>null</c>, wenn die Zeile waehrend des Lesens entfernt wurde.</summary>
public sealed record SyncEntry(long Number, object? Item);
