using Huskety.App.Application.Today;

namespace Huskety.App.Tests.Today;

internal sealed class CountingTodayService : ITodayService
{
    public int Calls { get; private set; }

    /// <summary>Haelt das Laden an, bis die Aufgabe abgeschlossen ist.</summary>
    public Task Gate { get; init; } = Task.CompletedTask;

    public async Task<IReadOnlyList<TodayTaskDto>> GetTodayAsync(CancellationToken cancellationToken)
    {
        Calls++;
        await Gate;
        return [];
    }
}
