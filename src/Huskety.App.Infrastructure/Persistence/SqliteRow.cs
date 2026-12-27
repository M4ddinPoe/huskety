using Huskety.Domain.Todos;
using Microsoft.Data.Sqlite;

namespace Huskety.App.Infrastructure.Persistence;

/// <summary>Liest Domain-Werte aus einer Ergebniszeile; Gegenstueck zu <see cref="SqliteParameters"/>.</summary>
internal sealed class SqliteRow(SqliteDataReader reader)
{
    public Guid Guid(string name) => System.Guid.Parse(String(name));

    public Guid? NullableGuid(string name) =>
        reader.IsDBNull(reader.GetOrdinal(name)) ? null : Guid(name);

    public string String(string name) => reader.GetString(reader.GetOrdinal(name));

    public long Long(string name) => reader.GetInt64(reader.GetOrdinal(name));

    public int Int(string name) => (int)Long(name);

    public bool Bool(string name) => Long(name) != 0;

    public DateTimeOffset Time(string name) => new(Long(name), TimeSpan.Zero);

    public DateTimeOffset? NullableTime(string name) =>
        reader.IsDBNull(reader.GetOrdinal(name)) ? null : Time(name);

    public DateOnly? NullableDate(string name) =>
        reader.IsDBNull(reader.GetOrdinal(name))
            ? null
            : DateOnly.ParseExact(String(name), "yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture);

    public TimeOnly? NullableClock(string name) =>
        reader.IsDBNull(reader.GetOrdinal(name))
            ? null
            : TimeOnly.ParseExact(String(name), "HH:mm:ss", System.Globalization.CultureInfo.InvariantCulture);

    /// <summary>Wanduhrzeit ohne Zeitzone (Text "yyyy-MM-ddTHH:mm:ss").</summary>
    public DateTime? NullableMoment(string name) =>
        reader.IsDBNull(reader.GetOrdinal(name))
            ? null
            : DateTime.ParseExact(String(name), "yyyy-MM-dd'T'HH:mm:ss", System.Globalization.CultureInfo.InvariantCulture);

    public int? NullableInt(string name) =>
        reader.IsDBNull(reader.GetOrdinal(name)) ? null : Int(name);

    public TEnum Enum<TEnum>(string name)
        where TEnum : struct, Enum => (TEnum)System.Enum.ToObject(typeof(TEnum), Long(name));

    /// <summary>Liest Wert (<c>name</c>) und Aenderungszeitpunkt (<c>nameUpdatedAt</c>) zusammen; fuer Felder, die nur lokal bleiben.</summary>
    public Stamped<T> StampedLocal<T>(string name, Func<string, T> read) =>
        new(read(name), Time(name + "UpdatedAt"));

    /// <summary>Liest zusaetzlich die Geraete-ID (<c>nameDeviceId</c>); NULL bedeutet dieses Geraet.</summary>
    public Stamped<T> Stamped<T>(string name, Func<string, T> read) =>
        StampedLocal(name, read) with { DeviceId = NullableGuid(name + "DeviceId") ?? System.Guid.Empty };
}
