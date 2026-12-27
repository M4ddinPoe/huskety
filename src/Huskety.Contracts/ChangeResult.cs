namespace Huskety.Contracts;

/// <summary>
/// <c>Status</c> ist <c>accepted</c> oder <c>rejected</c>. <c>Reason</c> nennt bei Ablehnung einen stabilen Schluessel:
/// <c>unknownKind</c>, <c>unknownField</c>, <c>invalidValue</c>, <c>idTaken</c>, <c>notDeleted</c>
/// (<c>purged</c> auf einem Eintrag, der nicht geloescht ist) oder <c>unknownReference</c> (<c>listId</c>/<c>folderId</c>
/// verweist auf einen Eintrag, der dem Konto nicht gehoert oder nicht existiert; er muss vor der Referenz angelegt sein,
/// auch innerhalb derselben Sendung).
/// </summary>
public sealed record ChangeResult(Guid ChangeId, string Status, string? Reason);
