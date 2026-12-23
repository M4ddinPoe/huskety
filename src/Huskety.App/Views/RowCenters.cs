using Avalonia;
using Avalonia.Controls;

namespace Huskety.App.Views;

/// <summary>Zeilenmitten einer Liste fuer <see cref="DropIndex"/>, auch bei gescrollter (virtualisierter) Liste.</summary>
internal static class RowCenters
{
    public static List<double?> Of(ItemsControl group, int count)
    {
        var centers = new List<double?>(count);
        for (var i = 0; i < count; i++)
        {
            centers.Add(group.ContainerFromIndex(i) is Control row
                ? row.TranslatePoint(new Point(0, row.Bounds.Height / 2), group)?.Y
                : null);
        }

        return centers;
    }
}
