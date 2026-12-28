namespace Rag.Core.Pipeline;

/// <summary>Runs the pipeline once at the start, then every time the schedule says so.</summary>
/// <param name="run">One run. It returns false if the whole run failed, for example because Azure can't be reached.</param>
/// <param name="waitUntil">Waits until a point in time. A parameter, so that tests don't really have to wait.</param>
public sealed class PipelineScheduler(
    RunSchedule schedule, Func<Task<bool>> run, Func<DateTimeOffset, CancellationToken, Task> waitUntil, TimeProvider clock)
{
    /// <summary>How long to wait after each failed run. After the last one, the next scheduled run is the next try.</summary>
    private static readonly TimeSpan[] RetryDelays = [TimeSpan.FromMinutes(1), TimeSpan.FromMinutes(5), TimeSpan.FromMinutes(15)];

    /// <summary>Continues until it is stopped.</summary>
    public async Task RunAsync(CancellationToken stop)
    {
        while (true)
        {
            for (var tries = 0; !await run() && tries < RetryDelays.Length; tries++)
                await waitUntil(clock.GetUtcNow() + RetryDelays[tries], stop);

            await waitUntil(schedule.NextAfter(clock.GetUtcNow()), stop);
        }
    }

    /// <summary>Looks at the clock at least once an hour, so a computer that was asleep doesn't miss its run by much.</summary>
    public static async Task WaitUntilAsync(DateTimeOffset time, CancellationToken stop)
    {
        for (var left = time - DateTimeOffset.UtcNow; left > TimeSpan.Zero; left = time - DateTimeOffset.UtcNow)
            await Task.Delay(left < TimeSpan.FromHours(1) ? left : TimeSpan.FromHours(1), stop);
    }
}
