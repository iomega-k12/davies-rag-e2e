using Microsoft.Extensions.AI;
using Rag.Core.Models;

namespace Rag.Core.Answering;

/// <summary>Sends the prompt to the model, without tools and without the chat.</summary>
public sealed class ModelAnswerWriter(IChatClient model) : IAnswerWriter
{
    public async Task<WrittenDraft> WriteAsync(PreparedAnswer prepared, IReadOnlyList<ChatMessage> corrections, CancellationToken cancel = default)
    {
        var response = await model.GetResponseAsync<AnswerDraft>([.. prepared.Prompt, .. corrections], JsonReply.Options, cancellationToken: cancel);
        return new WrittenDraft(response.Text, response.TryGetResult(out var draft) ? draft : null);
    }
}
