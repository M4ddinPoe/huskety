using Huskety.App.Tests.Lists;
using Huskety.App.ViewModels;
using Huskety.App.ViewModels.Lists;

namespace Huskety.App.Tests;

public sealed class MainViewModelTests
{
    [Fact]
    public async Task Title_Neu_IstNichtLeer()
    {
        using var fixture = await ListFixture.CreateAsync();
        var viewModel = new MainViewModel(new ListsViewModel(fixture.Service, fixture.Folders));

        Assert.False(string.IsNullOrWhiteSpace(viewModel.Title));
    }

    [Fact]
    public async Task EmptyStateText_Neu_KommtAusDenRessourcen()
    {
        using var fixture = await ListFixture.CreateAsync();
        var viewModel = new MainViewModel(new ListsViewModel(fixture.Service, fixture.Folders));

        Assert.NotEqual(nameof(MainViewModel.EmptyStateText), viewModel.EmptyStateText);
    }
}
