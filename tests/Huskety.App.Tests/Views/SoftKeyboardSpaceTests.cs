using Avalonia;
using Huskety.App.Views;

namespace Huskety.App.Tests.Views;

public sealed class SoftKeyboardSpaceTests
{
    [Fact]
    public void Covered_KeyboardOverView_ReturnsOverlap()
    {
        var keyboard = new Rect(0, 500, 400, 300);

        var covered = SoftKeyboardSpace.Covered(800, keyboard, isOpen: true);

        Assert.Equal(300, covered);
    }

    [Fact]
    public void Covered_WindowAlreadyResized_ReturnsZero()
    {
        // Das System hat das Fenster schon verkleinert: die Tastatur beginnt erst unter der Ansicht.
        var keyboard = new Rect(0, 500, 400, 300);

        var covered = SoftKeyboardSpace.Covered(500, keyboard, isOpen: true);

        Assert.Equal(0, covered);
    }

    [Fact]
    public void Covered_KeyboardClosed_ReturnsZero()
    {
        var keyboard = new Rect(0, 500, 400, 300);

        var covered = SoftKeyboardSpace.Covered(800, keyboard, isOpen: false);

        Assert.Equal(0, covered);
    }

    [Fact]
    public void Covered_EmptyRect_ReturnsZero()
    {
        var covered = SoftKeyboardSpace.Covered(800, default, isOpen: true);

        Assert.Equal(0, covered);
    }
}
