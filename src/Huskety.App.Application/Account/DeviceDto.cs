namespace Huskety.App.Application.Account;

/// <summary>Ein angemeldetes Geraet des Kontos.</summary>
/// <param name="Id">ID der Sitzung.</param>
/// <param name="Name">Geraetename.</param>
/// <param name="LastUsedAt">Letzte Nutzung in UTC.</param>
/// <param name="IsCurrent">Dieses Geraet.</param>
public sealed record DeviceDto(Guid Id, string Name, DateTimeOffset LastUsedAt, bool IsCurrent);
