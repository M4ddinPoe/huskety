using Huskety.App.Application.Today;

namespace Huskety.App.Tests.Today;

internal sealed class CountingTodayService : ITodayService
{
    public int Calls { get; private set; }

    public Task<IReadOnlyList<TodayTaskDto>> GetTodayAsync(CancellationToken cancellationToken)
    {
        Calls++;
        return Task.FromResult<IReadOnlyList<TodayTaskDto>>([]);
    }
}
