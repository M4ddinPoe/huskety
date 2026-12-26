namespace Huskety.Server.Application.Sync;

/// <summary>Erzeugt <see cref="Prepared{T}"/>.</summary>
internal static class PreparedChange
{
    /// <summary>Die Aktion, wenn der Wert gueltig war, sonst die Ablehnung.</summary>
    public static Prepared<T> When<T>(bool valid, Action<T> apply) =>
        valid ? new(apply, null) : new(null, SyncReasons.InvalidValue);

    /// <summary>
    /// Wie <see cref="When{T}"/> fuer ein Feld, das auf einen Eintrag der Art <paramref name="kind"/> verweist. Der Eintrag
    /// muss dem Konto gehoeren (auch im Papierkorb: ein gleichzeitiges Loeschen auf einem anderen Geraet darf den Verweis nicht
    /// verwerfen). <c>null</c> loest den Verweis und braucht keine Pruefung.
    /// </summary>
    public static Prepared<T> WhenReferencing<T>(bool valid, string kind, Guid? target, Action<T> apply) =>
        valid ? new(apply, null, target is { } id ? new Reference(kind, id) : null) : new(null, SyncReasons.InvalidValue);

    public static Prepared<T> UnknownField<T>() => new(null, SyncReasons.UnknownField);
}
