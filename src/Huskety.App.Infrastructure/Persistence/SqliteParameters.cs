using Huskety.Domain.Todos;
using Microsoft.Data.Sqlite;

namespace Huskety.App.Infrastructure.Persistence;

/// <summary>Schreibt Domain-Werte in Befehlsparameter: Guid als Text, Zeit als Unix-Millisekunden, bool als 0/1.</summary>
internal sealed class SqliteParameters(SqliteCommand command)
{
    public void Add(string name, object? value) =>
        command.Parameters.AddWithValue("@" + name, Convert(value));

    /// <summary>Schreibt Wert und Aenderungszeitpunkt in <c>name</c> und <c>nameUpdatedAt</c>.</summary>
    public void AddStamped<T>(string name, Stamped<T> field)
    {
        Add(name, field.Value);
        Add(name + "UpdatedAt", field.UpdatedAt);
    }

    private static object Convert(object? value) => value switch
    {
        null => DBNull.Value,
        Guid guid => guid.ToString(),
        bool flag => flag ? 1L : 0L,
        DateTimeOffset time => time.ToUnixTimeMilliseconds(),
        Enum option => System.Convert.ToInt64(option, System.Globalization.CultureInfo.InvariantCulture),
        int number => (long)number,
        _ => value,
    };
}
