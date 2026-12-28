using Huskety.App.Application;
using Huskety.App.Application.Reminders;
using Huskety.App.Tests.Lists;

namespace Huskety.App.Tests.Reminders;

/// <summary>Die Erlaubnis fuer Meldungen wird beim Setzen einer Erinnerung erfragt, nicht beim Start (US-501c).</summary>
public sealed class ReminderPermissionTests
{
    private static readonly CancellationToken _none = CancellationToken.None;

    [Fact]
    public async Task SetAsync_ErinnerungGesetzt_FragtNachDerErlaubnis()
    {
        using var fixture = await ListFixture.CreateAsync();
        using var gate = new WriteGate();
        var permission = new CountingPermission();
        var service = new ReminderService(fixture.Tasks, gate, fixture.Clock, permission);
        var task = await fixture.AddTaskAsync((await fixture.Service.CreateAsync("Liste", _none)).Id);

        await service.SetAsync(task.Id, ReminderDto.At(new DateOnly(2030, 1, 1), new TimeOnly(9, 0)), _none);

        Assert.Equal(1, permission.Requests);
    }

    [Fact]
    public async Task SetAsync_ErinnerungEntfernt_FragtNicht()
    {
        using var fixture = await ListFixture.CreateAsync();
        using var gate = new WriteGate();
        var permission = new CountingPermission();
        var service = new ReminderService(fixture.Tasks, gate, fixture.Clock, permission);
        var task = await fixture.AddTaskAsync((await fixture.Service.CreateAsync("Liste", _none)).Id);

        await service.SetAsync(task.Id, null, _none);

        Assert.Equal(0, permission.Requests);
    }

    [Fact]
    public async Task SetAsync_SpeichernScheitert_FragtNicht()
    {
        using var fixture = await ListFixture.CreateAsync();
        using var gate = new WriteGate();
        var permission = new CountingPermission();
        var service = new ReminderService(fixture.Tasks, gate, fixture.Clock, permission);

        await Assert.ThrowsAsync<KeyNotFoundException>(() =>
            service.SetAsync(Guid.NewGuid(), ReminderDto.At(new DateOnly(2030, 1, 1), new TimeOnly(9, 0)), _none));

        Assert.Equal(0, permission.Requests);
    }
}
