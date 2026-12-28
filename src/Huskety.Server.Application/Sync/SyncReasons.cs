namespace Huskety.Server.Application.Sync;

/// <summary>Stabile Gruende fuer abgelehnte Aenderungen (<c>reason</c> im <c>ChangeResult</c>).</summary>
internal static class SyncReasons
{
    public const string UnknownKind = "unknownKind";
    public const string UnknownField = "unknownField";
    public const string InvalidValue = "invalidValue";
    public const string UnknownReference = "unknownReference";
    public const string IdTaken = "idTaken";
    public const string NotDeleted = "notDeleted";
    public const string Purged = "purged";
}
