using System.Text.Json;
using Microsoft.Agents.AI;
using Microsoft.Extensions.AI;
using Rag.Api.Users;
using Rag.Core.Answering;

namespace Rag.Api.Agent;

/// <summary>Lets the agent write the draft. Everything before and after it is the same pipeline as on the command line.</summary>
/// <param name="session">The saved session of the chat, or null for a new one.</param>
internal sealed class AgentAnswerWriter(AgentFactory agents, JsonElement? session, UserPreferences preferences, AssistantTools tools) : IAnswerWriter
{
    public async Task<WrittenDraft> WriteAsync(PreparedAnswer prepared, IReadOnlyList<ChatMessage> corrections, CancellationToken cancel = default)
    {
        var agent = agents.Create(prepared, corrections, preferences, prepared.UsesTools ? tools.Start(prepared.Sources.Count) : []);

        // Each attempt starts from the saved session, and the changed one is thrown away. So a rejected draft is never remembered.
        var chat = session is { } saved ? await agent.DeserializeSessionAsync(saved, cancellationToken: cancel) : await agent.CreateSessionAsync(cancel);
        var response = await agent.RunAsync<AnswerDraft>(prepared.Question, chat, cancellationToken: cancel);
        var draft = Read(response);

        // "That city isn't supported" is an answer too, but the model often calls it none. The tool's own words then say it.
        if (draft is { Answered: false } && prepared.Sources.Count == 0 && tools.Sources.Count > 0)
            draft = new AnswerDraft(true, string.Join("\n\n", tools.Sources.Select(source => $"{source.Chunk.Text} [{source.Number}]")));
        return new WrittenDraft(response.Text, draft) { ToolSources = prepared.UsesTools ? tools.Sources : [] };
    }

    private static AnswerDraft? Read(AgentResponse<AnswerDraft> response)
    {
        try
        {
            return response.Result;
        }
        catch (Exception ex) when (ex is JsonException or InvalidOperationException)
        {
            return null;
        }
    }
}
