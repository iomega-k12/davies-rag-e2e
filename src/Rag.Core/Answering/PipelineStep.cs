namespace Rag.Core.Answering;

/// <summary>A finished step, to show progress. It never contains text from a document.</summary>
/// <param name="Detail">For example "5 sources".</param>
public sealed record PipelineStep(string Name, string Detail, TimeSpan Time);
