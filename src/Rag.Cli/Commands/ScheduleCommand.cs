using System.Diagnostics;
using System.Runtime.InteropServices;
using Qdrant.Client;
using Rag.Core.Configuration;
using Rag.Core.Pipeline;

namespace Rag.Cli.Commands;

/// <summary>Runs the pipeline now and then on a schedule, until it is stopped. This is what the container does.</summary>
internal static class ScheduleCommand
{
    public static async Task<int> RunAsync(ProjectPaths paths, Settings settings, FolderRules rules, QdrantClient qdrant)
    {
        var schedule = new RunSchedule(settings.PipelineSchedule, settings.PipelineTimeZone);
        JsonLog.Write("started", new { Schedule = settings.PipelineSchedule, TimeZone = settings.PipelineTimeZone });

        // Ctrl+C sends SIGINT, and "docker compose stop" sends SIGTERM.
        using var stop = new CancellationTokenSource();
        using var interrupt = PosixSignalRegistration.Create(PosixSignal.SIGINT, RequestStop);
        using var terminate = PosixSignalRegistration.Create(PosixSignal.SIGTERM, RequestStop);

        var pipeline = IngestPipelineFactory.Create(paths, settings, rules, qdrant);
        var scheduler = new PipelineScheduler(
            schedule, () => TryRunAsync(pipeline, paths.Data, stop.Token), LogAndWaitAsync, TimeProvider.System);
        try
        {
            await scheduler.RunAsync(stop.Token);
        }
        catch (OperationCanceledException) when (stop.IsCancellationRequested)
        {
            JsonLog.Write("stopped", new { });
        }
        return 0;

        void RequestStop(PosixSignalContext signal)
        {
            signal.Cancel = true; // We stop by ourselves, after the PDF that is being processed.
            stop.Cancel();
        }
    }

    private static async Task<bool> TryRunAsync(IngestPipeline pipeline, string dataFolder, CancellationToken stop)
    {
        var clock = Stopwatch.StartNew();
        try
        {
            var results = await pipeline.RunAsync(dataFolder, stop: stop);
            foreach (var result in results)
                JsonLog.Write("file", result);

            JsonLog.Write("run_finished", new
            {
                Seconds = Math.Round(clock.Elapsed.TotalSeconds, 1),
                Counts = Enum.GetValues<IngestStatus>()
                    .ToDictionary(status => status.ToString().ToLowerInvariant(), status => results.Count(result => result.Status == status)),
            });
            // A failed file is reported, but trying the whole run again wouldn't repair it.
            return true;
        }
        catch (Exception ex) when (!stop.IsCancellationRequested)
        {
            // The container must survive every error. An unexpected one is named by its type, because its message isn't checked for secrets.
            JsonLog.Write("run_failed", new { Error = ErrorMessages.For(ex) ?? $"Unexpected error: {ex.GetType().Name}" });
            return false;
        }
    }

    private static Task LogAndWaitAsync(DateTimeOffset time, CancellationToken stop)
    {
        JsonLog.Write("waiting", new { NextRun = time });
        return PipelineScheduler.WaitUntilAsync(time, stop);
    }
}
