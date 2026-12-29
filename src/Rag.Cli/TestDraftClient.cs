using System.Text.Json;
using Microsoft.Extensions.AI;
using Rag.Core.Answering;

namespace Rag.Cli;

/// <summary>Gives a fixed text as the first draft, then lets the real model write. It shows what the checks do with a wrong answer.</summary>
internal sealed class TestDraftClient(IChatClient model, string draft) : DelegatingChatClient(model)
{
    private bool _isUsed;

    public override Task<ChatResponse> GetResponseAsync(IEnumerable<ChatMessage> messages, ChatOptions? options = null, CancellationToken cancellationToken = default)
    {
        if (_isUsed)
            return base.GetResponseAsync(messages, options, cancellationToken);

        _isUsed = true;
        var reply = JsonSerializer.Serialize(new AnswerDraft(true, draft), JsonSerializerOptions.Web);
        return Task.FromResult(new ChatResponse(new ChatMessage(ChatRole.Assistant, reply)));
    }
}
