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
    private readonly DragGeometry _geometry;
    private readonly int _index;

    public ListDrag(ItemsControl group, IList<ListItemViewModel> items, ListItemViewModel item)
        : this(Enumerable.Range(0, items.Count).Select(group.ContainerFromIndex).ToList(), items.IndexOf(item), item)
    {
    }

    internal ListDrag(List<Control?> rows, int index, ListItemViewModel item)
    {
        Item = item;
        _index = index;
        Target = index;
        _rows = rows;
        _geometry = new DragGeometry(_rows.Select(row => row?.Bounds ?? default).ToList(), _index);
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
        var clamped = _geometry.Clamp(offset);
        Shift(_rows[_index], clamped);
        Target = _geometry.TargetFor(clamped);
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

        _rows[_index]?.Classes.Add("dragShift");
        Shift(_rows[_index], _geometry.SettleOffset(Target));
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
        for (var i = 0; i < _rows.Count; i++)
        {
            if (i != _index)
            {
                Shift(_rows[i], _geometry.ShiftOf(i, Target));
            }
        }
    }

    private static void Shift(Control? row, double offset)
    {
        if (row is not null)
        {
            row.RenderTransform = TransformOperations.Parse(string.Create(CultureInfo.InvariantCulture, $"translateY({offset:0.##}px)"));
        }
    }
}
