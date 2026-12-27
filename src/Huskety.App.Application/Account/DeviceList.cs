namespace Huskety.App.Application.Account;

/// <summary>Geraeteliste samt Ergebnis des Abrufs.</summary>
/// <param name="Result">Ob die Liste geladen werden konnte.</param>
/// <param name="Devices">Die Geraete, leer wenn nicht geladen.</param>
public sealed record DeviceList(AccountActionResult Result, IReadOnlyList<DeviceDto> Devices);
