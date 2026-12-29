using Rag.Api.Chats;

namespace Rag.Api.Agent;

/// <summary>What a tool returns.</summary>
/// <param name="Text">For the model, and for the check of the answer. It speaks to the user, because it can also be the answer itself.</param>
/// <param name="Card">For the UI, or null.</param>
internal sealed record ToolResult(string Title, string Section, string Text, Card? Card)
{
    public bool Failed { get; init; }
}
