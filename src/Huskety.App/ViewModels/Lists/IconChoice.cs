using Lucide.Avalonia;

namespace Huskety.App.ViewModels.Lists;

/// <summary>Ein Symbol zur Auswahl im Listeneditor.</summary>
public sealed record IconChoice(string Name)
{
    public LucideIconKind Kind { get; } = IconKinds.Parse(Name);
}
