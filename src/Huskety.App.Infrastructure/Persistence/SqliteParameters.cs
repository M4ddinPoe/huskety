using Huskety.Domain.Todos;
using Microsoft.Data.Sqlite;

namespace Huskety.App.Infrastructure.Persistence;

/// <summary>Schreibt Domain-Werte in Befehlsparameter: Guid als Text, Zeit als UTC-Ticks (100 ns), bool als 0/1.</summary>
internal sealed class SqliteParameters(SqliteCommand command)
{
    public void Add(string name, object? value) =>
        command.Parameters.AddWithValue("@" + name, Convert(value));

    /// <summary>Schreibt Wert und Aenderungszeitpunkt in <c>name</c> und <c>nameUpdatedAt</c>; fuer Felder, die nur lokal bleiben.</summary>
    public void AddStampedLocal<T>(string name, Stamped<T> field)
    {
        Add(name, field.Value);
        Add(name + "UpdatedAt", field.UpdatedAt);
    }

    /// <summary>Schreibt zusaetzlich die schreibende Geraete-ID in <c>nameDeviceId</c> (leer = dieses Geraet, gespeichert als NULL).</summary>
    public void AddStamped<T>(string name, Stamped<T> field)
    {
        AddStampedLocal(name, field);
        Add(name + "DeviceId", field.DeviceId == Guid.Empty ? null : field.DeviceId);
    }

    private static object Convert(object? value) => value switch
    {
        null => DBNull.Value,
        Guid guid => guid.ToString(),
        bool flag => flag ? 1L : 0L,
        DateTimeOffset time => time.UtcTicks,
        DateOnly day => day.ToString("yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture),
        DateTime moment => moment.ToString("yyyy-MM-dd'T'HH:mm:ss", System.Globalization.CultureInfo.InvariantCulture),
        TimeOnly clock => clock.ToString("HH:mm:ss", System.Globalization.CultureInfo.InvariantCulture),
        Enum option => System.Convert.ToInt64(option, System.Globalization.CultureInfo.InvariantCulture),
        int number => (long)number,
        _ => value,
    };
}
