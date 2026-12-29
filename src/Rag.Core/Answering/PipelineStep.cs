namespace Rag.Core.Answering;

/// <summary>A finished step, to show progress. It can name what is searched next, so show it only to the user who asked, and don't log it.</summary>
/// <param name="Detail">For example "5 sources".</param>
public sealed record PipelineStep(string Name, string Detail, TimeSpan Time)
{
    /// <summary>Only for the plan: the names of the sources that are searched next.</summary>
    public IReadOnlyList<string> Sources { get; init; } = [];
}
