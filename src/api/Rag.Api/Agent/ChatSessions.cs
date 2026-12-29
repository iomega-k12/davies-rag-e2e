using System.Text.Json;
using Microsoft.Agents.AI;
using Microsoft.Extensions.AI;

namespace Rag.Api.Agent;

/// <summary>Reads and writes the agent's saved session. It holds only questions and checked answers.</summary>
/// <remarks>Found text isn't in it: it would be sent again with every later message, even after the user has lost access to it.</remarks>
internal sealed class ChatSessions(AgentFactory agents)
{
    public async Task<IReadOnlyList<ChatMessage>> ReadAsync(JsonElement? saved, CancellationToken cancel = default)
    {
        if (saved is not { } json)
            return [];
        var session = await agents.CreateEmpty().DeserializeSessionAsync(json, cancellationToken: cancel);
        return session.TryGetInMemoryChatHistory(out var messages) ? messages : [];
    }

    public async Task<JsonElement> WriteAsync(IReadOnlyList<ChatMessage> messages, CancellationToken cancel = default)
    {
        var agent = agents.CreateEmpty();
        var session = await agent.CreateSessionAsync(cancel);
        session.SetInMemoryChatHistory([.. messages]);
        return await agent.SerializeSessionAsync(session, cancellationToken: cancel);
    }
}
