namespace Huskety.Server.Application.Abstractions;

/// <summary>Ein Eintrag (<c>StoredFolder</c>, <c>StoredList</c>, <c>StoredTask</c>) oder eine <c>Tombstone</c> mit ihrer Aenderungsnummer.</summary>
public sealed record SyncEntry(long Number, object Item);
