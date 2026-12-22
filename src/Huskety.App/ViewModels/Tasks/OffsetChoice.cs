namespace Huskety.App.ViewModels.Tasks;

/// <summary>Eine Auswahl "Erinnerung vor der Faelligkeit"; <paramref name="Minutes"/> ist null bei "Keine".</summary>
public sealed record OffsetChoice(int? Minutes, string Name);
