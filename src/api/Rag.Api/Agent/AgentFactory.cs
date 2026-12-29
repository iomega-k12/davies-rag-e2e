using Microsoft.Agents.AI;
using Microsoft.Extensions.AI;
using Rag.Api.Users;
using Rag.Core.Answering;
using Rag.Core.Models;

namespace Rag.Api.Agent;

/// <summary>Builds an agent for one message: the model, plus what this message needs. Nothing is shared between users.</summary>
internal sealed class AgentFactory(IChatClient model)
{
    /// <summary>An agent without sources or tools, to read and write saved sessions.</summary>
    public AIAgent CreateEmpty() => new ChatClientAgent(model, new ChatClientAgentOptions { Name = "Assistant" });

    /// <param name="corrections">The rejected draft and what is wrong with it, or empty.</param>
    /// <param name="tools">Empty if the question needs none. A model can't misuse a tool that it doesn't have.</param>
    public ChatClientAgent Create(PreparedAnswer prepared, IReadOnlyList<ChatMessage> corrections, UserPreferences preferences, IReadOnlyList<AITool> tools)
    {
        List<AIContextProvider> providers = [new RagContextProvider(prepared, corrections)];
        if (tools.Count > 0)
            providers.Add(new PreferencesProvider(preferences));

        var options = JsonReply.Options.Clone();
        options.Tools = [.. tools];
        return new ChatClientAgent(model, new ChatClientAgentOptions { Name = "Assistant", ChatOptions = options, AIContextProviders = providers });
    }
}
