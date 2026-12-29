namespace Rag.Api.Data;

/// <summary>A row of dbo.Chats.</summary>
internal sealed class ChatRow
{
    public required Guid ChatId { get; init; }
    public required string UserId { get; init; }
    public required string Title { get; init; }
    public required DateTime CreatedAt { get; init; }
    public required DateTime UpdatedAt { get; set; }

    /// <summary>What the model remembers: the agent's session as JSON. Null if every message was stopped by a guard.</summary>
    public string? SessionJson { get; set; }

    public List<MessageRow> Messages { get; init; } = [];
}
