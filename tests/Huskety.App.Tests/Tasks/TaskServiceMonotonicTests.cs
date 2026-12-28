using Huskety.App.Tests.Lists;

namespace Huskety.App.Tests.Tasks;

/// <summary>Ein Geraet schreibt dasselbe Feld nie zweimal mit gleichem Zeitstempel (US-407).</summary>
public sealed class TaskServiceMonotonicTests
{
    private static readonly CancellationToken _ct = CancellationToken.None;

    [Fact]
    public async Task RenameAsync_ZweiAenderungenImSelbenTick_ZweiterStempelIstGroesser()
    {
        using var fixture = await ListFixture.CreateAsync();
        var list = await fixture.Service.CreateAsync("Liste", _ct);
        var task = await fixture.TaskService.AddAsync(list.Id, "Eins", _ct);
        fixture.Clock.Advance(TimeSpan.FromMinutes(1));

        await fixture.TaskService.RenameAsync(task.Id, "Zwei", _ct);
        var first = (await fixture.Tasks.FindAsync(task.Id, _ct))!.Title.UpdatedAt;
        await fixture.TaskService.RenameAsync(task.Id, "Drei", _ct);
        var second = (await fixture.Tasks.FindAsync(task.Id, _ct))!.Title;

        Assert.True(second.UpdatedAt > first);
        Assert.Equal("Drei", second.Value);
    }
}
