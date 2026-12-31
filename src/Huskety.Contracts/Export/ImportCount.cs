namespace Huskety.Contracts.Export;

/// <summary>Zahl der angelegten und der uebersprungenen Eintraege einer Art (uebersprungen: die Id war schon vergeben).</summary>
public sealed record ImportCount(int Imported, int Skipped);
