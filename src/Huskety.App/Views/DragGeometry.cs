using Avalonia;

namespace Huskety.App.Views;

/// <summary>Die Rechnerei eines Ziehvorgangs auf den Zeilenplaetzen einer Gruppe, ganz ohne Oberflaechenelemente.</summary>
internal sealed class DragGeometry(IReadOnlyList<Rect> slots, int index)
{
    /// <summary>Haelt die gezogene Zeile innerhalb der Gruppe.</summary>
    public double Clamp(double offset)
    {
        var slot = slots[index];
        return Math.Clamp(offset, slots[0].Top - slot.Top, slots[^1].Bottom - slot.Bottom);
    }

    /// <summary>Mit der vorderen Kante gerechnet weicht eine Nachbarzeile, sobald sie zur Haelfte verdeckt ist.</summary>
    public int TargetFor(double clampedOffset)
    {
        var slot = slots[index];
        var edge = clampedOffset < 0 ? slot.Top + clampedOffset : slot.Bottom + clampedOffset;
        return DropIndex.Compute(slots.Select(rect => (double?)rect.Center.Y).ToList(), index, edge);
    }

    /// <summary>Um wie viel die Zeile <paramref name="row"/> Platz macht, wenn die gezogene Zeile bei <paramref name="target"/> landet.</summary>
    public double ShiftOf(int row, int target)
    {
        var height = slots[index].Height;
        if (row > index && row <= target)
        {
            return -height;
        }

        return row < index && row >= target ? height : 0;
    }

    /// <summary>Um wie viel die gezogene Zeile verschoben sein muss, um genau auf dem Platz <paramref name="target"/> zu liegen.</summary>
    public double SettleOffset(int target)
    {
        var slot = slots[index];
        return target > index ? slots[target].Bottom - slot.Bottom : slots[target].Top - slot.Top;
    }
}
