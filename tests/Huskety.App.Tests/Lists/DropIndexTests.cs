using Huskety.App.Views;

namespace Huskety.App.Tests.Lists;

public sealed class DropIndexTests
{
    [Fact]
    public void Compute_AllRealized_CountsRowsAboveDropPoint()
    {
        double?[] centers = [10, 30, 50, 70];

        var index = DropIndex.Compute(centers, draggedIndex: 0, y: 60);

        Assert.Equal(2, index);
    }

    [Fact]
    public void Compute_ScrolledList_CountsUnrealizedRowsAboveViewport()
    {
        double?[] centers = [null, null, null, 10, 30, 50, null, null];

        var index = DropIndex.Compute(centers, draggedIndex: 3, y: 40);

        Assert.Equal(4, index);
    }

    [Fact]
    public void Compute_UnrealizedRowsBelowViewport_AreNotCounted()
    {
        double?[] centers = [10, 30, 50, null, null];

        var index = DropIndex.Compute(centers, draggedIndex: 0, y: 100);

        Assert.Equal(2, index);
    }

    [Fact]
    public void Compute_DraggedRowUnrealized_IsExcluded()
    {
        double?[] centers = [null, null, 10, 30];

        var index = DropIndex.Compute(centers, draggedIndex: 0, y: 0);

        Assert.Equal(1, index);
    }
}
