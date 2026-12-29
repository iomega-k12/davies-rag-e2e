using System.Collections.Concurrent;
using Rag.Core.Answering;

namespace Rag.Api.Chats;

/// <summary>Turns the finished steps of the pipeline into events, and says what happens next.</summary>
internal sealed class StepReporter(Action<StepView> report) : IProgress<PipelineStep>
{
    private readonly ConcurrentQueue<StepView> _done = new();

    /// <summary>For the saved message.</summary>
    public IReadOnlyList<StepView> Finished => [.. _done];

    /// <summary>The first event. It needs no model, so the user sees it at once.</summary>
    public void Start() => Begin("Guard", "Reading your question");

    public void StartWriting() => Begin("Write", "Writing the answer");

    /// <summary>Sources are searched at the same time, so this can be called from several threads.</summary>
    public void Report(PipelineStep step)
    {
        var view = new StepView(step.Name, StepView.Done, step.Detail, Math.Round(step.Time.TotalSeconds, 1));
        _done.Enqueue(view);
        report(view);

        if (step.Sources.Select(Describe).OfType<string>().ToList() is { Count: > 0 } places)
            Begin("Search", $"Searching {string.Join(", ", places)}");
        else if (step.Name.StartsWith("Write", StringComparison.Ordinal))
            Begin("Check", "Checking the answer");
    }

    private void Begin(string name, string detail) => report(new StepView(name, StepView.Running, detail, null));

    /// <returns>Null for the tools, because they aren't searched.</returns>
    private static string? Describe(string source) => source switch
    {
        "us_policy" => "US policies",
        "eu_policy" => "EU policies",
        "financial" => "company reports",
        "customer_database" => "customer records",
        "online" => "the internet",
        "assistant_tools" => null,
        _ => source,
    };
}
