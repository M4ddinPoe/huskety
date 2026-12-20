using Avalonia.Media;
using Huskety.App.Application.Lists;
using Lucide.Avalonia;

namespace Huskety.App.ViewModels.Lists;

/// <summary>Eine Zeile der Listenuebersicht.</summary>
public sealed class ListItemViewModel(ListDto list)
{
    public Guid Id { get; } = list.Id;

    public string Name { get; } = list.Name;

    public string Color { get; } = list.Color;

    public string Icon { get; } = list.Icon;

    public int TaskCount { get; } = list.TaskCount;

    public IBrush ColorBrush { get; } = Brush.Parse(list.Color);

    public bool UseDarkIcon { get; } = ListPalette.PrefersDarkIcon(list.Color);

    public LucideIconKind IconKind { get; } = IconKinds.Parse(list.Icon);
}
