using Avalonia.Media;
using CommunityToolkit.Mvvm.ComponentModel;
using Huskety.App.Application.Lists;
using Huskety.App.Resources;
using Lucide.Avalonia;

namespace Huskety.App.ViewModels.Lists;

/// <summary>Eine Zeile der Listenuebersicht.</summary>
public sealed partial class ListItemViewModel(ListDto list) : ObservableObject
{
    [ObservableProperty]
    private bool _isSelected;

    [ObservableProperty]
    private int _taskCount = list.TaskCount;

    public Guid Id { get; } = list.Id;

    public bool IsInbox { get; } = list.IsInbox;

    /// <summary>Der Eingang heisst in der Oberflaeche immer wie in der Sprache des Nutzers, nicht wie gespeichert.</summary>
    public string Name { get; } = list.IsInbox ? Strings.Inbox : list.Name;

    public string Color { get; } = list.Color;

    public string Icon { get; } = list.Icon;

    public Guid? FolderId { get; } = list.FolderId;

    public IBrush ColorBrush { get; } = Brush.Parse(list.Color);

    public bool UseDarkIcon { get; } = ListPalette.PrefersDarkIcon(list.Color);

    public LucideIconKind IconKind { get; } = IconKinds.Parse(list.Icon);
}
