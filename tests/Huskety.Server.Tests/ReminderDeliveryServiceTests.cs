using Huskety.Server.Api.Composition;
using Huskety.Server.Application.Reminders;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;

namespace Huskety.Server.Tests;

public sealed class ReminderDeliveryServiceTests
{
    private static readonly CancellationToken _ct = TestContext.Current.CancellationToken;

    [Fact]
    public async Task Service_Start_PrueftSofortUndNach30SekundenErneutAuchNachEinemFehler()
    {
        var runs = 0;
        var secondRun = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var clock = new SkippingTimeProvider();
        var start = clock.GetUtcNow();
        var waitedBeforeFirst = TimeSpan.MinValue;
        var delivery = new CountingDelivery(() =>
        {
            if (++runs == 1)
            {
                waitedBeforeFirst = clock.GetUtcNow() - start;
                throw new InvalidOperationException("Datenbank nicht erreichbar");
            }

            secondRun.TrySetResult();
            return Task.CompletedTask;
        });
        await using var services = new ServiceCollection()
            .AddLogging()
            .AddLocalization()
            .AddSingleton<IReminderDeliveryUseCase>(delivery)
            .BuildServiceProvider();
        using var service = new ReminderDeliveryService(
            services.GetRequiredService<IServiceScopeFactory>(), NullLogger<ReminderDeliveryService>.Instance)
        {
            Clock = clock,
        };

        await service.StartAsync(_ct);
        await secondRun.Task.WaitAsync(TimeSpan.FromSeconds(30), _ct);
        await service.StopAsync(_ct);

        Assert.Equal(2, runs);
        Assert.Equal(TimeSpan.Zero, waitedBeforeFirst);
        Assert.Equal(ReminderSchedule.Interval, clock.GetUtcNow() - start);
    }

    private sealed class CountingDelivery(Func<Task> run) : IReminderDeliveryUseCase
    {
        public Task RunAsync(string hiddenTitleText, CancellationToken cancellationToken) => run();
    }
}
