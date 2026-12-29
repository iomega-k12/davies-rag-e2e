namespace Rag.Api.Data;

/// <summary>A row of dbo.Messages: what the user sees when the chat is opened again.</summary>
internal sealed class MessageRow
{
    public long MessageId { get; init; }
    public Guid ChatId { get; init; }

    /// <summary>"user" or "assistant".</summary>
    public required string Role { get; init; }

    public required string Text { get; init; }

    /// <summary>Sources, cards and steps as JSON. Null for a question.</summary>
    public string? DetailsJson { get; init; }

    public required DateTime CreatedAt { get; init; }
}
