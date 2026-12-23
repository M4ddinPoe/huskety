using System.Globalization;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Media.Transformation;
using Huskety.App.ViewModels.Lists;

namespace Huskety.App.Views;

/// <summary>Ein laufender Ziehvorgang: verschiebt die Zeilen einer Gruppe nur optisch und kennt die Zielposition.</summary>
internal sealed class ListDrag
{
    // Etwas laenger als DurationDrag in Spacing.axaml, damit das Einrasten vor dem Neuaufbau zu Ende ist.
    private static readonly TimeSpan _settleTime = TimeSpan.FromMilliseconds(180);

    private readonly List<Control?> _rows;
    private readonly List<Rect> _slots;
    private readonly int _index;

    public ListDrag(ItemsControl group, IList<ListItemViewModel> items, ListItemViewModel item)
    {
        Item = item;
        _index = items.IndexOf(item);
        Target = _index;
        _rows = Enumerable.Range(0, items.Count).Select(group.ContainerFromIndex).ToList();
        _slots = _rows.Select(row => row?.Bounds ?? default).ToList();
    }

    public ListItemViewModel Item { get; }

    /// <summary>Die Position, an der die Liste beim Loslassen landet.</summary>
    public int Target { get; private set; }

    public void Begin()
    {
        for (var i = 0; i < _rows.Count; i++)
        {
            _rows[i]?.Classes.Add(i == _index ? "dragged" : "dragShift");
        }
    }

    /// <summary>Folgt dem Zeiger, bleibt dabei aber innerhalb der Gruppe.</summary>
    public void MoveBy(double offset)
    {
        var slot = _slots[_index];
        var clamped = Math.Clamp(offset, _slots[0].Top - slot.Top, _slots[^1].Bottom - slot.Bottom);
        Shift(_rows[_index], clamped);

        // Mit der vorderen Kante gerechnet weicht eine Nachbarzeile, sobald sie zur Haelfte verdeckt ist.
        var edge = clamped < 0 ? slot.Top + clamped : slot.Bottom + clamped;
        Target = DropIndex.Compute(_slots.Select(rect => (double?)rect.Center.Y).ToList(), _index, edge);
        MakeRoom();
    }

    /// <summary>Laesst die Zeile an ihren Platz gleiten; meldet, ob sich die Reihenfolge geaendert hat.</summary>
    public async Task<bool> SettleAsync(bool cancel)
    {
        if (cancel)
        {
            Target = _index;
            MakeRoom();
        }

        var slot = _slots[_index];
        _rows[_index]?.Classes.Add("dragShift");
        Shift(_rows[_index], Target > _index ? _slots[Target].Bottom - slot.Bottom : _slots[Target].Top - slot.Top);
        await Task.Delay(_settleTime);
        return Target != _index;
    }

    /// <summary>Entfernt alle optischen Verschiebungen ohne Animation.</summary>
    public void Reset()
    {
        foreach (var row in _rows.OfType<Control>())
        {
            row.Classes.Remove("dragShift");
            row.Classes.Remove("dragged");
            row.ClearValue(Visual.RenderTransformProperty);
        }
    }

    private void MakeRoom()
    {
        var height = _slots[_index].Height;
        for (var i = 0; i < _rows.Count; i++)
        {
            if (i != _index)
            {
                Shift(_rows[i], ShiftOf(i, height));
            }
        }
    }

    private double ShiftOf(int i, double height)
    {
        if (i > _index && i <= Target)
        {
            return -height;
        }

        return i < _index && i >= Target ? height : 0;
    }

    private static void Shift(Control? row, double offset)
    {
        if (row is not null)
        {
            row.RenderTransform = TransformOperations.Parse(string.Create(CultureInfo.InvariantCulture, $"translateY({offset:0.##}px)"));
        }
    }
}
