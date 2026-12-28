using Microsoft.Extensions.AI;

namespace Rag.Core.Answering;

/// <summary>The last questions and answers of a chat, so that a follow-up question can be understood.</summary>
public sealed class Conversation
{
    /// <summary>3 questions and their answers. Older ones mostly distract.</summary>
    private const int Kept = 6;

    private readonly List<ChatMessage> _messages = [];

    public IReadOnlyList<ChatMessage> Messages => _messages;

    public void Add(string question, Answer answer)
    {
        // The source numbers belong to the old answer. In the next one, they mean other sources.
        _messages.AddRange([new(ChatRole.User, question), new(ChatRole.Assistant, Citations.Remove(answer.Text))]);
        if (_messages.Count > Kept)
            _messages.RemoveRange(0, _messages.Count - Kept);
    }
}
