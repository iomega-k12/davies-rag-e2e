using Microsoft.Extensions.AI;
using Rag.Core.Models;
using Rag.Core.Prompts;

namespace Rag.Core.Caching;

/// <summary>Decides whether two questions ask for the same thing.</summary>
/// <remarks>
/// Similarity can't. "Is theft from my car covered?" and "Is theft of my car covered?" are 0.97 similar and have
/// different answers. Many questions that do mean the same reach only 0.7.
/// </remarks>
public sealed class SameQuestionChecker(IChatClient model)
{
    private readonly PromptTemplate _template = PromptTemplate.Load("same-question");

    /// <returns>The index of the stored question with the same meaning, or null.</returns>
    public async Task<int?> FindAsync(string question, IReadOnlyList<string> stored, CancellationToken cancel = default)
    {
        var prompt = _template.Fill(new Dictionary<string, string>
        {
            ["stored"] = string.Join('\n', stored.Select((text, index) => $"{index + 1}: {text.ReplaceLineEndings(" ")}")),
            ["question"] = question.ReplaceLineEndings(" "),
        });
        var response = await model.GetResponseAsync<SameQuestionVerdict>(prompt, JsonReply.Options, cancellationToken: cancel);
        return response.TryGetResult(out var verdict) && verdict is { IsSame: true, Closest: > 0 } && verdict.Closest <= stored.Count
            ? verdict.Closest - 1 : null;
    }
}
