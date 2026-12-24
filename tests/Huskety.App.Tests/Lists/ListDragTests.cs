using Avalonia;
using Avalonia.Controls;
using Huskety.App.Application.Lists;
using Huskety.App.ViewModels.Lists;
using Huskety.App.Views;

namespace Huskety.App.Tests.Lists;

public sealed class ListDragTests
{
    private static ListItemViewModel Item(string name) =>
        new(new ListDto(Guid.NewGuid(), name, "blue", "list", 0));

    // Drei Zeilen der Hoehe 20 untereinander.
    private static List<Control?> Rows()
    {
        var rows = new List<Control?>();
        for (var i = 0; i < 3; i++)
        {
            var row = new Border { Width = 100, Height = 20 };
            row.Measure(new Size(100, 20));
            row.Arrange(new Rect(0, i * 20, 100, 20));
            rows.Add(row);
        }

        return rows;
    }

    [Theory]
    [InlineData(0, false)]
    [InlineData(5.9, false)]
    [InlineData(6, true)]
    [InlineData(-6, true)]
    [InlineData(-5.9, false)]
    public void ExceedsThreshold_Offset_UsesSixPixels(double offset, bool expected)
    {
        var result = ListDragController.ExceedsThreshold(offset);

        Assert.Equal(expected, result);
    }

    [Fact]
    public Task Begin_Rows_MarksDraggedAndShiftedRows() => UiThread.RunAsync(() =>
    {
        var rows = Rows();
        var drag = new ListDrag(rows, 1, Item("B"));

        drag.Begin();

        Assert.Contains("dragged", rows[1]!.Classes);
        Assert.Contains("dragShift", rows[0]!.Classes);
        Assert.Contains("dragShift", rows[2]!.Classes);
        return Task.CompletedTask;
    });

    [Fact]
    public Task MoveBy_PastNextRow_ChangesTarget() => UiThread.RunAsync(() =>
    {
        var drag = new ListDrag(Rows(), 0, Item("A"));
        drag.Begin();

        drag.MoveBy(40);

        Assert.Equal(2, drag.Target);
        return Task.CompletedTask;
    });

    [Fact]
    public Task SettleAsync_Cancel_KeepsPositionAndReturnsFalse() => UiThread.RunAsync(async () =>
    {
        var drag = new ListDrag(Rows(), 0, Item("A"));
        drag.Begin();
        drag.MoveBy(40);

        var moved = await drag.SettleAsync(cancel: true);

        Assert.False(moved);
        Assert.Equal(0, drag.Target);
    });

    [Fact]
    public Task SettleAsync_AfterMove_ReturnsTrue() => UiThread.RunAsync(async () =>
    {
        var drag = new ListDrag(Rows(), 0, Item("A"));
        drag.Begin();
        drag.MoveBy(40);

        var moved = await drag.SettleAsync(cancel: false);

        Assert.True(moved);
    });

    [Fact]
    public Task Reset_AfterDrag_RemovesClassesAndTransforms() => UiThread.RunAsync(() =>
    {
        var rows = Rows();
        var drag = new ListDrag(rows, 0, Item("A"));
        drag.Begin();
        drag.MoveBy(40);

        drag.Reset();

        Assert.All(rows, row =>
        {
            Assert.Empty(row!.Classes);
            Assert.Null(row.RenderTransform);
        });
        return Task.CompletedTask;
    });

    [Fact]
    public Task FinishAsync_Released_SavesNewPosition() => UiThread.RunAsync(async () =>
    {
        var saved = new List<int>();
        var controller = new ListDragController(new Border(), (_, index) => { saved.Add(index); return Task.CompletedTask; });
        var drag = new ListDrag(Rows(), 0, Item("A"));
        controller.StartDrag(drag);
        drag.MoveBy(40);

        await controller.FinishAsync(cancel: false);

        Assert.Equal([2], saved);
    });

    [Fact]
    public Task FinishAsync_Escape_DoesNotSaveAndResetsRows() => UiThread.RunAsync(async () =>
    {
        var rows = Rows();
        var saved = 0;
        var controller = new ListDragController(new Border(), (_, _) => { saved++; return Task.CompletedTask; });
        var drag = new ListDrag(rows, 0, Item("A"));
        controller.StartDrag(drag);
        drag.MoveBy(40);

        await controller.FinishAsync(cancel: true);

        Assert.Equal(0, saved);
        Assert.All(rows, row => Assert.Empty(row!.Classes));
    });

    [Fact]
    public Task PointerCaptureLost_DuringDrag_CancelsWithoutSaving() => UiThread.RunAsync(async () =>
    {
        var rows = Rows();
        var saved = 0;
        var view = new Border();
        var controller = new ListDragController(view, (_, _) => { saved++; return Task.CompletedTask; });
        var drag = new ListDrag(rows, 0, Item("A"));
        controller.StartDrag(drag);
        drag.MoveBy(40);

        var pointer = new Avalonia.Input.Pointer(Avalonia.Input.Pointer.GetNextFreeId(), Avalonia.Input.PointerType.Mouse, true);
        view.RaiseEvent(new Avalonia.Input.PointerCaptureLostEventArgs(view, pointer));
        await Task.Delay(400);

        Assert.Equal(0, saved);
        Assert.All(rows, row => Assert.Empty(row!.Classes));
    });

    [Fact]
    public Task FinishAsync_SaveFails_ReportsErrorAndResetsRows() => UiThread.RunAsync(async () =>
    {
        var rows = Rows();
        var failures = new List<Exception>();
        var controller = new ListDragController(
            new Border(), (_, _) => throw new InvalidOperationException("fail"), failures.Add);
        var drag = new ListDrag(rows, 0, Item("A"));
        controller.StartDrag(drag);
        drag.MoveBy(40);

        await controller.FinishAsync(cancel: false);

        Assert.IsType<InvalidOperationException>(Assert.Single(failures));
        Assert.All(rows, row => Assert.Empty(row!.Classes));
    });

    [Fact]
    public Task FinishAsync_AfterFailure_AllowsNextDrag() => UiThread.RunAsync(async () =>
    {
        var calls = 0;
        var controller = new ListDragController(
            new Border(), (_, _) => ++calls == 1 ? throw new InvalidOperationException() : Task.CompletedTask, _ => { });
        var first = new ListDrag(Rows(), 0, Item("A"));
        controller.StartDrag(first);
        first.MoveBy(40);
        await controller.FinishAsync(cancel: false);
        var second = new ListDrag(Rows(), 0, Item("A"));
        controller.StartDrag(second);
        second.MoveBy(40);

        await controller.FinishAsync(cancel: false);

        Assert.Equal(2, calls);
    });
}
