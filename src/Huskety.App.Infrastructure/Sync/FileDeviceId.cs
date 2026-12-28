using System.Text.Json;
using Huskety.App.Application.Abstractions;
using Huskety.Domain.Todos;

namespace Huskety.App.Infrastructure.Sync;

/// <summary>
/// Die Geraete-ID als kleine JSON-Datei neben der Datenbank. Sie ist kein Geheimnis und bleibt bei Abmelden und Kontowechsel
/// gleich (anders als <c>account.json</c>). Eine fehlende oder unlesbare Datei erzeugt eine neue ID.
/// </summary>
internal sealed class FileDeviceId(IDatabasePathProvider paths, TimeProvider time) : IDeviceIdProvider
{
    private const string _fileName = "device.json";

    private readonly object _gate = new();
    private Guid? _cached;

    public Guid DeviceId
    {
        get
        {
            lock (_gate)
            {
                return _cached ??= ReadOrCreate();
            }
        }
    }

    private string FilePath => Path.Combine(Path.GetDirectoryName(paths.DatabasePath) ?? string.Empty, _fileName);

    private Guid ReadOrCreate()
    {
        try
        {
            if (File.Exists(FilePath) && JsonSerializer.Deserialize<DeviceFile>(File.ReadAllText(FilePath)) is { DeviceId: { } id } && id != Guid.Empty)
            {
                return id;
            }
        }
        catch (Exception exception) when (exception is JsonException or IOException or UnauthorizedAccessException)
        {
            // Unlesbar: unten wird eine neue ID angelegt.
        }

        var created = EntityId.New(time);
        Write(created);
        return created;
    }

    private void Write(Guid id)
    {
        var folder = Path.GetDirectoryName(FilePath);
        if (!string.IsNullOrEmpty(folder))
        {
            Directory.CreateDirectory(folder);
        }

        var temp = FilePath + ".tmp";
        File.WriteAllText(temp, JsonSerializer.Serialize(new DeviceFile(id)));
        File.Move(temp, FilePath, overwrite: true);
    }

    private sealed record DeviceFile(Guid? DeviceId);
}
