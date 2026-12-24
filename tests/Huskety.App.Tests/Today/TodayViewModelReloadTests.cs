using Huskety.App.Tests.Lists;
using Huskety.App.ViewModels.Today;

namespace Huskety.App.Tests.Today;

public sealed class TodayViewModelReloadTests
{
    [Fact]
    public async Task RequestReloadAsync_ZweiAufrufeInKurzerFolge_LaedtNurEinmal()
    {
        using var fixture = await ListFixture.CreateAsync();
        var loading = new TaskCompletionSource();
        var service = new CountingTodayService { Gate = loading.Task };
        var viewModel = new TodayViewModel(service, fixture.TaskService, new ManualTimeProvider());

        // Ohne UI-Thread koennte das erste Laden sonst schon fertig sein, bevor die zweite Anforderung kommt.
        var first = viewModel.RequestReloadAsync();
        var second = viewModel.RequestReloadAsync();
        loading.SetResult();
        await Task.WhenAll(first, second);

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
