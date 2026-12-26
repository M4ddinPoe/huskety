namespace Huskety.Contracts;

/// <summary>
/// <c>Status</c> ist <c>accepted</c> oder <c>rejected</c>. <c>Reason</c> nennt bei Ablehnung einen stabilen Schluessel:
/// <c>unknownKind</c>, <c>unknownField</c>, <c>invalidValue</c>, <c>idTaken</c> oder <c>notDeleted</c>
/// (<c>purged</c> auf einem Eintrag, der nicht geloescht ist).
/// </summary>
public sealed record ChangeResult(Guid ChangeId, string Status, string? Reason);
