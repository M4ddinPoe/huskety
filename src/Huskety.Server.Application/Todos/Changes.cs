namespace Huskety.Server.Application.Todos;

/// <summary>Erzeugt <see cref="Change{T}"/> aus den Feldern einer Anlage-Anfrage: ein fehlender Wert zaehlt als nicht gesendet.</summary>
internal static class Changes
{
    public static Change<T?> Of<T>(T? value)
        where T : class => new(value is not null, value);

    public static Change<T?> Of<T>(T? value)
        where T : struct => new(value.HasValue, value);
}
