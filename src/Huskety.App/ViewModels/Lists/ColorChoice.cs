using Avalonia.Media;

namespace Huskety.App.ViewModels.Lists;

/// <summary>Eine Farbe zur Auswahl im Listeneditor.</summary>
public sealed record ColorChoice(string Hex)
{
    public IBrush Brush { get; } = Avalonia.Media.Brush.Parse(Hex);
}
