using Microsoft.Extensions.AI;

namespace Rag.Core.Models;

/// <summary>The options for every call that needs JSON back.</summary>
internal static class JsonReply
{
    public static ChatOptions Options { get; } = new()
    {
        // A little thinking first. Without it, the model often applied an EU value to a question about the US.
        Reasoning = new ReasoningOptions { Effort = ReasoningEffort.Low },

        // Azure then enforces the fields. Otherwise they are only a hint, and 1 in 10 replies had another shape.
        AdditionalProperties = new() { ["strict"] = true },
    };
}
