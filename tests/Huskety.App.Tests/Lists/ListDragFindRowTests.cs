using Avalonia.Controls;
using Avalonia.Controls.Presenters;
using Avalonia.Controls.Templates;
using Huskety.App.Application.Lists;
using Huskety.App.ViewModels.Lists;
using Huskety.App.Views;

namespace Huskety.App.Tests.Lists;

public sealed class ListDragFindRowTests
{
    private static ListItemViewModel Item(string name) =>
        new(new ListDto(Guid.NewGuid(), name, "blue", "list", 0));

    private static ItemsControl Group(IList<ListItemViewModel> items, Control? content = null)
    {
        var group = new ItemsControl
        {
            ItemsSource = items,
            Template = new FuncControlTemplate<ItemsControl>((_, scope) =>
                new ItemsPresenter { Name = "PART_ItemsPresenter" }.RegisterInNameScope(scope)),
            ItemTemplate = new FuncDataTemplate<ListItemViewModel>((_, _) => content ?? new Border { Child = new TextBlock() }),
        };
        group.ApplyTemplate();
        var presenter = (ItemsPresenter)group.Presenter!;
        presenter.ApplyTemplate();
        presenter.Panel?.Measure(new Avalonia.Size(100, 100));
        return group;
    }

    [Fact]
    public Task FindRow_SourceInsideRow_ReturnsDragForThatRow() => UiThread.RunAsync(() =>
    {
        var items = new List<ListItemViewModel> { Item("A"), Item("B") };
        var group = Group(items);
        var row = (Control)group.ContainerFromIndex(1)!;
        ((ContentPresenter)row).UpdateChild();
        var inner = (Control)((ContentPresenter)row).Child!;

        Assert.Same(group, ItemsControl.ItemsControlFromItemContainer(row));
        Assert.Same(items[1], row.DataContext);
        Assert.Same(row, Avalonia.VisualTree.VisualExtensions.GetVisualParent(inner));
        Assert.Same(items[1], inner.DataContext);
        var drag = ListDragController.FindRow(inner);

        Assert.NotNull(drag);
        Assert.Same(items[1], drag.Item);
        Assert.Equal(1, drag.Target);
        return Task.CompletedTask;
    });

    [Fact]
    public Task FindRow_SourceOutsideAnyRow_ReturnsNull() => UiThread.RunAsync(() =>
    {
        var drag = ListDragController.FindRow(new Border { Child = new TextBlock() });

        Assert.Null(drag);
        return Task.CompletedTask;
    });

    [Fact]
    public Task FindRow_NestedGroup_ResolvesInnermostGroup() => UiThread.RunAsync(() =>
    {
        var inner = new List<ListItemViewModel> { Item("X"), Item("Y") };
        var outerItems = new List<ListItemViewModel> { Item("Folder") };
        var innerGroup = Group(inner);
        _ = Group(outerItems, innerGroup);
        var target = (Control)innerGroup.ContainerFromIndex(0)!;

        var drag = ListDragController.FindRow(target);

        Assert.NotNull(drag);
        Assert.Same(inner[0], drag.Item);
        return Task.CompletedTask;
    });
}
