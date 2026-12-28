using Cronos;

namespace Rag.Core.Pipeline;

/// <summary>When the pipeline runs, for example "0 2 * * *" for 02:00 every day.</summary>
public sealed class RunSchedule
{
    private readonly CronExpression _cron;
    private readonly TimeZoneInfo _timeZone;

    public RunSchedule(string cron, string timeZone)
    {
        _cron = CronExpression.TryParse(cron, out var parsed)
            ? parsed
            : throw new RagException($"The schedule '{cron}' isn't valid. Example for 02:00 every day: 0 2 * * *");
        _timeZone = TimeZoneInfo.TryFindSystemTimeZoneById(timeZone, out var found)
            ? found
            : throw new RagException($"The time zone '{timeZone}' isn't known. Example: Europe/Berlin");
    }

    /// <summary>The first run after the given time.</summary>
    public DateTimeOffset NextAfter(DateTimeOffset time) =>
        _cron.GetNextOccurrence(time, _timeZone) ?? throw new RagException("The schedule never runs. Check its day and month.");
}
