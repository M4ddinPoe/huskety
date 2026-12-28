namespace Huskety.App.Application.Abstractions;

/// <summary>Die Geraete-ID dieser Installation (UUIDv7, kein Geheimnis). Sie wird einmal erzeugt und bleibt bei Abmelden und Kontowechsel gleich.</summary>
public interface IDeviceIdProvider
{
    Guid DeviceId { get; }
}
