using Microsoft.Agents.AI;
using Microsoft.Extensions.AI;
using Rag.Core.Answering;

namespace Rag.Api.Agent;

/// <summary>Gives the agent the rules and the sources that the pipeline prepared. This is where RAG meets the agent.</summary>
/// <remarks>It doesn't search: a provider can't stop a run, and a refused or cached question needs no agent at all.</remarks>
/// <param name="corrections">The rejected draft and what is wrong with it, or empty.</param>
internal sealed class RagContextProvider(PreparedAnswer prepared, IReadOnlyList<ChatMessage> corrections) : AIContextProvider
{
    protected override ValueTask<AIContext> ProvideAIContextAsync(InvokingContext context, CancellationToken cancellationToken = default) => new(new AIContext
    {
        // Only our own rules are instructions. The sources stay in a message, because text from outside must never have that rank.
        Instructions = prepared.Prompt[0].Text,
        Messages = [.. prepared.Prompt.Skip(1), .. corrections],
    });
}
