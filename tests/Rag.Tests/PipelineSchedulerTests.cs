using Rag.Core;
using Rag.Core.Pipeline;

namespace Rag.Tests;

public class PipelineSchedulerTests
{
    private static readonly DateTimeOffset Noon = new(2026, 1, 15, 12, 0, 0, TimeSpan.Zero);

    [Fact]
    public async Task Runs_at_once_and_then_on_the_schedule() =>
        Assert.Equal([Noon.AddHours(14), Noon.AddHours(38)], await WaitsAsync(2, _ => true));

    [Fact]
    public async Task A_failed_run_is_tried_3_more_times() =>
        // After 1, 5 and 15 minutes. Then the next try is the scheduled one at 02:00.
        Assert.Equal(
            [Noon.AddMinutes(1), Noon.AddMinutes(6), Noon.AddMinutes(21), Noon.AddHours(14)],
            await WaitsAsync(4, _ => false));

    [Fact]
    public async Task Retrying_ends_as_soon_as_a_run_works() =>
        Assert.Equal([Noon.AddMinutes(1), Noon.AddHours(14)], await WaitsAsync(2, run => run == 2));

    [Fact]
    public void The_schedule_uses_the_time_zone() =>
        // In January, 02:00 in Berlin is 01:00 UTC.
        Assert.Equal(Noon.AddHours(13), new RunSchedule("0 2 * * *", "Europe/Berlin").NextAfter(Noon).ToUniversalTime());

    [Theory]
    [InlineData("every day", "UTC")]
    [InlineData("0 2 * * *", "Mars")]
    public void A_wrong_setting_is_reported(string cron, string timeZone) =>
        Assert.Throws<RagException>(() => new RunSchedule(cron, timeZone));

    /// <summary>Records the times the scheduler waits for, and moves the clock there instead of waiting.</summary>
    private static async Task<List<DateTimeOffset>> WaitsAsync(int count, Func<int, bool> run)
    {
        var clock = new TestClock { Now = Noon };
        var waits = new List<DateTimeOffset>();
        var runs = 0;
        var scheduler = new PipelineScheduler(new RunSchedule("0 2 * * *", "UTC"), () => Task.FromResult(run(++runs)), Wait, clock);

        await Assert.ThrowsAsync<OperationCanceledException>(() => scheduler.RunAsync(CancellationToken.None));
        return waits;

        Task Wait(DateTimeOffset time, CancellationToken stop)
        {
            waits.Add(time);
            clock.Now = time;
            return waits.Count < count ? Task.CompletedTask : throw new OperationCanceledException();
        }
    }

    private sealed class TestClock : TimeProvider
    {
        public DateTimeOffset Now { get; set; }
        public override DateTimeOffset GetUtcNow() => Now;
    }
}
