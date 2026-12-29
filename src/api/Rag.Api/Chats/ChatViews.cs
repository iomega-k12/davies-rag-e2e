namespace Rag.Api.Chats;

/// <summary>A line in the list of chats.</summary>
public sealed record ChatSummary(Guid ChatId, string Title, DateTimeOffset UpdatedAt);

/// <param name="Role">"user" or "assistant".</param>
/// <param name="Details">Null for a question.</param>
public sealed record MessageView(string Role, string Text, DateTimeOffset CreatedAt, ReplyDetails? Details);

/// <summary>What belongs to an answer besides its text.</summary>
/// <param name="Status">"answered", "declined" if there is no reliable answer, or "stopped" if a guard refused it.</param>
public sealed record ReplyDetails(
    string Status, bool FromCache, IReadOnlyList<SourceView> Sources, IReadOnlyList<Card> Cards, IReadOnlyList<StepView> Steps);

/// <summary>A whole chat.</summary>
public sealed record ChatView(Guid ChatId, string Title, DateTimeOffset UpdatedAt, IReadOnlyList<MessageView> Messages);

/// <summary>The reply to a message, all at once.</summary>
public sealed record ChatReply(ChatSummary Chat, string Text, ReplyDetails Details);
