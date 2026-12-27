namespace Huskety.Domain.Todos;

/// <summary>Vorgaben rund um Faelligkeiten, die App-Dienste und das Schema-Skript gemeinsam nutzen.</summary>
public static class DueDefaults
{
    /// <summary>Uhrzeit, auf die sich "Minuten vor der Faelligkeit" bezieht, wenn die Faelligkeit nur einen Tag hat.</summary>
    public static TimeOnly TimeWithoutClock { get; } = new(9, 0);
}
