using Avalonia.Media;
using CommunityToolkit.Mvvm.ComponentModel;
using Huskety.App.Application.Lists;
using Lucide.Avalonia;

namespace Huskety.App.ViewModels.Lists;

/// <summary>Eine Zeile der Listenuebersicht.</summary>
public sealed partial class ListItemViewModel(ListDto list) : ObservableObject
{
    [ObservableProperty]
    private bool _isSelected;

    public Guid Id { get; } = list.Id;

    public string Name { get; } = list.Name;

    public string Color { get; } = list.Color;

    public string Icon { get; } = list.Icon;

    public int TaskCount { get; } = list.TaskCount;

    public Guid? FolderId { get; } = list.FolderId;

    public IBrush ColorBrush { get; } = Brush.Parse(list.Color);

    public bool UseDarkIcon { get; } = ListPalette.PrefersDarkIcon(list.Color);

    public LucideIconKind IconKind { get; } = IconKinds.Parse(list.Icon);
}
