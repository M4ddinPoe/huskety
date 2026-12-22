using Huskety.App.Application.Reminders;
using Huskety.App.Application.Tasks;
using Huskety.App.Tests.Lists;
using Huskety.App.ViewModels.Tasks;

namespace Huskety.App.Tests.Tasks;

public sealed class TaskCreatorFallbackTests
{
    private static readonly CancellationToken _none = CancellationToken.None;

    [Fact]
    public async Task CreateAsync_ErinnerungSchlaegtFehl_StelltTextAlsTitelWiederHerUndLoeschtFaelligkeit()
    {
        using var fixture = await ListFixture.CreateAsync();
        var list = await fixture.Service.CreateAsync("Liste", _none);
        var creator = new TaskCreator(fixture.TaskService, new FailingReminderService());
        var recognition = new DateRecognition("Zahnarzt", new DateOnly(2026, 3, 2), new TimeOnly(9, 0));

        var task = await creator.CreateAsync(list.Id, "Morgen 9 Uhr Zahnarzt", recognition);

        Assert.Equal("Morgen 9 Uhr Zahnarzt", task.Title);
        var saved = Assert.Single(await fixture.TaskService.GetTasksAsync(list.Id, _none));
        Assert.Equal("Morgen 9 Uhr Zahnarzt", saved.Title);
        Assert.Null(saved.DueDate);
        Assert.Null(saved.DueTime);
    }

    private sealed class FailingReminderService : IReminderService
    {
        public Task<ReminderDto?> GetAsync(Guid taskId, CancellationToken cancellationToken) => Task.FromResult<ReminderDto?>(null);

        public Task SetAsync(Guid taskId, ReminderDto? reminder, CancellationToken cancellationToken) =>
            throw new InvalidOperationException("Test");
    }
}
