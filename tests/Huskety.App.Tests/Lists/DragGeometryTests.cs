using Avalonia;
using Huskety.App.Views;

namespace Huskety.App.Tests.Lists;

public sealed class DragGeometryTests
{
    // Vier Zeilen der Hoehe 20 untereinander; gezogen wird die zweite (Index 1, Platz 20 bis 40).
    private static DragGeometry Create() => new(
        [new Rect(0, 0, 100, 20), new Rect(0, 20, 100, 20), new Rect(0, 40, 100, 20), new Rect(0, 60, 100, 20)],
        index: 1);

    [Theory]
    [InlineData(-50, -20)]
    [InlineData(100, 40)]
    [InlineData(5, 5)]
    public void Clamp_Offset_StaysWithinGroup(double offset, double expected)
    {
        var geometry = Create();

        var clamped = geometry.Clamp(offset);

        Assert.Equal(expected, clamped);
    }

    [Theory]
    [InlineData(0, 1)]
    [InlineData(-15, 0)]
    [InlineData(40, 3)]
    [InlineData(10, 1)]
    public void TargetFor_Offset_ReturnsDropPosition(double offset, int expected)
    {
        var geometry = Create();

        var target = geometry.TargetFor(offset);

        Assert.Equal(expected, target);
    }

    [Fact]
    public void ShiftOf_DraggedDown_RowsInBetweenMoveUp()
    {
        var geometry = Create();

        Assert.Equal(0, geometry.ShiftOf(0, target: 3));
        Assert.Equal(-20, geometry.ShiftOf(2, target: 3));
        Assert.Equal(-20, geometry.ShiftOf(3, target: 3));
    }

    [Fact]
    public void ShiftOf_DraggedUp_RowsInBetweenMoveDown()
    {
        var geometry = Create();

        Assert.Equal(20, geometry.ShiftOf(0, target: 0));
        Assert.Equal(0, geometry.ShiftOf(2, target: 0));
    }

    [Fact]
    public void ShiftOf_TargetUnchanged_NoRowMoves()
    {
        var geometry = Create();

        Assert.Equal(0, geometry.ShiftOf(0, target: 1));
        Assert.Equal(0, geometry.ShiftOf(2, target: 1));
    }

    [Theory]
    [InlineData(3, 40)]
    [InlineData(0, -20)]
    [InlineData(1, 0)]
    public void SettleOffset_Target_PlacesRowOnTargetSlot(int target, double expected)
    {
        var geometry = Create();

        var offset = geometry.SettleOffset(target);

        Assert.Equal(expected, offset);
    }
}
