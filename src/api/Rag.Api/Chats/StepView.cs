namespace Rag.Api.Chats;

/// <summary>A step of the pipeline, to show progress.</summary>
/// <param name="Status">"running" or "done".</param>
/// <param name="Detail">While it runs, a sentence for the user. Then what came out.</param>
/// <param name="Seconds">Null while it runs.</param>
public sealed record StepView(string Name, string Status, string Detail, double? Seconds)
{
    public const string Running = "running";
    public const string Done = "done";
}
