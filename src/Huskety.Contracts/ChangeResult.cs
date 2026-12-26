namespace Huskety.Contracts;

/// <summary>
/// <c>Status</c> ist <c>accepted</c> oder <c>rejected</c>. <c>Reason</c> nennt bei Ablehnung einen stabilen Schluessel:
/// <c>unknownKind</c>, <c>unknownField</c>, <c>invalidValue</c> oder <c>idTaken</c>.
/// </summary>
public sealed record ChangeResult(Guid ChangeId, string Status, string? Reason);
