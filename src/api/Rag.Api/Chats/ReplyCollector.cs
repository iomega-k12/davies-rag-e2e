using System.Text;
using Rag.Api.Errors;

namespace Rag.Api.Chats;

/// <summary>Puts the events of a stream together into one reply.</summary>
internal static class ReplyCollector
{
    /// <exception cref="ApiException">502: the stream ended with an error.</exception>
    public static async Task<ChatReply> CollectAsync(IAsyncEnumerable<ChatEvent> events)
    {
        var text = new StringBuilder();
        var steps = new List<StepView>();
        IReadOnlyList<SourceView> sources = [];
        IReadOnlyList<Card> cards = [];
        await foreach (var item in events)
        {
            switch (item.Data)
            {
                case TextData piece: text.Append(piece.Text); break;
                case StepView { Status: StepView.Done } step: steps.Add(step); break;
                case IReadOnlyList<SourceView> found: sources = found; break;
                case IReadOnlyList<Card> found: cards = found; break;
                case ErrorData: throw ApiException.Failed;
                case DoneData done: return new ChatReply(done.Chat, text.ToString(), new ReplyDetails(done.Status, done.FromCache, sources, cards, steps));
            }
        }
        throw ApiException.Failed;
    }
}
