using Microsoft.Extensions.AI;
using Rag.Core.Context;

namespace Rag.Core.Answering;

/// <summary>The questions and answers of a chat, so that a follow-up question can be understood.</summary>
/// <param name="earlier">The messages of a saved chat.</param>
public sealed class Conversation(HistorySummarizer summarizer, IReadOnlyList<ChatMessage>? earlier = null)
{
    /// <summary>A long chat starts with a summary of its older part.</summary>
    public IReadOnlyList<ChatMessage> Messages { get; private set; } = earlier ?? [];

    public async Task AddAsync(string question, Answer answer, CancellationToken cancel = default)
    {
        // The source numbers belong to the old answer. In the next one, they mean other sources.
        Messages = await summarizer.ShortenAsync(
            [.. Messages, new(ChatRole.User, question), new(ChatRole.Assistant, Citations.Remove(answer.Text))], cancel);
    }
}
