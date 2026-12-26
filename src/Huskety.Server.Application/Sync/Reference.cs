namespace Huskety.Server.Application.Sync;

/// <summary>Der Eintrag einer Art, auf den ein Feld verweist (etwa <c>listId</c> einer Aufgabe).</summary>
internal readonly record struct Reference(string Kind, Guid Id);
