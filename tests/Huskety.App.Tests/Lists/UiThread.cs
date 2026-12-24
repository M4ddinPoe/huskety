using System.Collections.Concurrent;

namespace Huskety.App.Tests.Lists;

/// <summary>Fuehrt Tests auf einem festen Thread mit Synchronisationskontext aus, wie ihn Avalonia-Steuerelemente erwarten.</summary>
internal static class UiThread
{
    private static readonly BlockingCollection<(SendOrPostCallback Callback, object? State)> _queue = [];
    private static readonly Thread _thread = Start();

    public static Task RunAsync(Func<Task> action)
    {
        var completion = new TaskCompletionSource();
        _queue.Add((_ => Run(action, completion), null));
        return completion.Task;
    }

    private static void Run(Func<Task> action, TaskCompletionSource completion)
    {
        try
        {
            action().ContinueWith(
                task =>
                {
                    if (task.IsFaulted)
                    {
                        completion.SetException(task.Exception!.InnerExceptions);
                    }
                    else
                    {
                        completion.SetResult();
                    }
                },
                TaskScheduler.FromCurrentSynchronizationContext());
        }
        catch (Exception ex)
        {
            completion.SetException(ex);
        }
    }

    private static Thread Start()
    {
        var thread = new Thread(Pump) { IsBackground = true, Name = "TestUi" };
        thread.Start();
        return thread;
    }

    private static void Pump()
    {
        SynchronizationContext.SetSynchronizationContext(new QueueContext());
        foreach (var (callback, state) in _queue.GetConsumingEnumerable())
        {
            callback(state);
        }
    }

    private sealed class QueueContext : SynchronizationContext
    {
        public override void Post(SendOrPostCallback d, object? state) => _queue.Add((d, state));
    }
}
