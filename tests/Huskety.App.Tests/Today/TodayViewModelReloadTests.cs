using Huskety.App.Tests.Lists;
using Huskety.App.ViewModels.Today;

namespace Huskety.App.Tests.Today;

public sealed class TodayViewModelReloadTests
{
    [Fact]
    public async Task RequestReloadAsync_ZweiAufrufeInKurzerFolge_LaedtNurEinmal()
    {
        using var fixture = await ListFixture.CreateAsync();
        var service = new CountingTodayService();
        var viewModel = new TodayViewModel(service, fixture.TaskService, new ManualTimeProvider());

        await Task.WhenAll(viewModel.RequestReloadAsync(), viewModel.RequestReloadAsync());

        Assert.Equal(1, service.Calls);
    }

    [Fact]
    public async Task RequestReloadAsync_NachAbgeschlossenemLaden_LaedtErneut()
    {
        using var fixture = await ListFixture.CreateAsync();
        var service = new CountingTodayService();
        var viewModel = new TodayViewModel(service, fixture.TaskService, new ManualTimeProvider());

        await viewModel.RequestReloadAsync();
        await viewModel.RequestReloadAsync();

        Assert.Equal(2, service.Calls);
    }
}
