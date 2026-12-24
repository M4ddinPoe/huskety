using Huskety.App.Application.Abstractions;

namespace Huskety.App.ViewModels.Settings;

/// <summary>Ein Eintrag der Themenauswahl.</summary>
public sealed record ThemeChoice(ThemeMode Mode, string Name);
