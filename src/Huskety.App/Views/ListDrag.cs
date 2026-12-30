using Avalonia.Controls;
using Huskety.App.ViewModels.Lists;

namespace Huskety.App.Views;

/// <summary>Ein laufender Ziehvorgang einer Liste innerhalb ihrer Gruppe (oberste Ebene oder Ordner).</summary>
internal sealed class ListDrag : RowDrag
{
    public ListDrag(ItemsControl group, IList<ListItemViewModel> items, ListItemViewModel item)
        : this(Enumerable.Range(0, items.Count).Select(group.ContainerFromIndex).ToList(), items.IndexOf(item), item)
    {
    }

    internal ListDrag(List<Control?> rows, int index, ListItemViewModel item)
        : base(rows, index) => Item = item;

    public ListItemViewModel Item { get; }
}
