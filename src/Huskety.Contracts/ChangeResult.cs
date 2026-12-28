namespace Huskety.Contracts;

/// <summary>
/// <c>Status</c> ist <c>accepted</c> oder <c>rejected</c>. <c>Reason</c> nennt bei Ablehnung einen stabilen Schluessel:
/// <c>unknownKind</c>, <c>unknownField</c>, <c>invalidValue</c>, <c>idTaken</c>, <c>notDeleted</c>
/// (<c>purged</c> auf einem Eintrag, der nicht geloescht ist) oder <c>unknownReference</c> (<c>listId</c>/<c>folderId</c>
/// verweist auf einen Eintrag, der dem Konto nicht gehoert oder nicht existiert; er muss vor der Referenz angelegt sein,
/// auch innerhalb derselben Sendung).
/// <c>ChangedAt</c> steht nur bei <c>accepted</c>, wenn der Server den Zeitstempel auf seine Zeit begrenzt hat
/// (mehr als 5 Minuten in der Zukunft). Die App uebernimmt den Wert lokal.
/// </summary>
public sealed record ChangeResult(Guid ChangeId, string Status, string? Reason, DateTimeOffset? ChangedAt = null);
