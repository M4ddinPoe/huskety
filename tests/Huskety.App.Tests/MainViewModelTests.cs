using Huskety.App.ViewModels;

namespace Huskety.App.Tests;

public sealed class MainViewModelTests
{
    [Fact]
    public void Title_Neu_IstNichtLeer()
    {
        var viewModel = new MainViewModel();

        Assert.False(string.IsNullOrWhiteSpace(viewModel.Title));
    }

    [Fact]
    public void EmptyStateText_Neu_KommtAusDenRessourcen()
    {
        var viewModel = new MainViewModel();

        Assert.NotEqual(nameof(MainViewModel.EmptyStateText), viewModel.EmptyStateText);
    }
}
