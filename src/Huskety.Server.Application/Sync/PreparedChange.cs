namespace Huskety.Server.Application.Sync;

/// <summary>Erzeugt <see cref="Prepared{T}"/>.</summary>
internal static class PreparedChange
{
    /// <summary>Die Aktion, wenn der Wert gueltig war, sonst die Ablehnung.</summary>
    public static Prepared<T> When<T>(bool valid, Action<T> apply) =>
        valid ? new(apply, null) : new(null, SyncReasons.InvalidValue);

    public static Prepared<T> UnknownField<T>() => new(null, SyncReasons.UnknownField);
}
