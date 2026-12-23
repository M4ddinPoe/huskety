using System.Collections.ObjectModel;
using Avalonia.Media;
using Huskety.App.Application.Lists;
using Huskety.App.Application.Today;
using Huskety.App.ViewModels.Lists;
using Lucide.Avalonia;

namespace Huskety.App.ViewModels.Today;

/// <summary>Die Aufgaben einer Liste in der Ansicht "Heute", mit Name, Farbe und Symbol der Liste als Kopf.</summary>
public sealed class TodayGroupViewModel(TodayTaskDto first, IReadOnlyList<TodayItemViewModel> items)
{
    public string Name { get; } = items[0].ListName;

    public IBrush ColorBrush { get; } = Brush.Parse(ListPalette.IsValidColor(first.ListColor) ? first.ListColor : ListPalette.Colors[0]);

    public bool UseDarkIcon { get; } = ListPalette.PrefersDarkIcon(first.ListColor);

    public LucideIconKind IconKind { get; } = IconKinds.Parse(first.ListIcon);

    public ObservableCollection<TodayItemViewModel> Items { get; } = new(items);
}
