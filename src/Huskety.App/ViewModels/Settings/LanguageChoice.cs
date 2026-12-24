namespace Huskety.App.ViewModels.Settings;

/// <summary>Ein Eintrag der Sprachauswahl; <paramref name="Code"/> ist null bei "Systemsprache".</summary>
public sealed record LanguageChoice(string? Code, string Name);
