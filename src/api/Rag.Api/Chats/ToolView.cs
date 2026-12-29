namespace Rag.Api.Chats;

/// <summary>A tool that the agent uses.</summary>
/// <param name="CallId">The same for the start and the end of one call.</param>
/// <param name="Status">"running", "done" or "failed".</param>
public sealed record ToolView(string CallId, string Name, string Status, Card? Result)
{
    public const string Running = "running";
    public const string Done = "done";
    public const string Failed = "failed";
}
