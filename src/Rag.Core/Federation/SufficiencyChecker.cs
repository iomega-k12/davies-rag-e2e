using Microsoft.Extensions.AI;
using Rag.Core.Answering;
using Rag.Core.Context;
using Rag.Core.Models;
using Rag.Core.Prompts;
using Rag.Core.Routing;

namespace Rag.Core.Federation;

/// <summary>Asks whether the sources found so far are enough, and if not, what to search next.</summary>
public sealed class SufficiencyChecker(IChatClient model)
{
    private readonly PromptTemplate _template = PromptTemplate.Load("sufficiency");

    /// <param name="searched">The questions searched so far.</param>
    /// <param name="allowed">The sources of this user. Whatever else the model names is ignored.</param>
    /// <returns>The next plan. Null if the sources are enough, or if searching again wouldn't help.</returns>
    public async Task<QueryPlan?> FindNextAsync(
        string question, IReadOnlyList<Source> sources, IReadOnlyList<string> searched, IReadOnlyList<DocumentSource> allowed, CancellationToken cancel = default)
    {
        var text = sources.Count > 0 ? SourceFormatter.Format(sources) : "(none)";
        var prompt = _template.Fill(new Dictionary<string, string>
        {
            ["sources"] = text,
            ["places"] = string.Join('\n', allowed.Select(QueryPlanner.Describe)),
            ["searched"] = string.Join('\n', searched.Select(search => $"- {search}")),
            ["question"] = question,
        });

        SufficiencyVerdict? verdict;
        try
        {
            var response = await model.GetResponseAsync<SufficiencyVerdict>(prompt, JsonReply.Options, cancellationToken: cancel);
            if (!response.TryGetResult(out verdict) || verdict is null)
                return null;
        }
        catch (Exception) when (!cancel.IsCancellationRequested)
        {
            // The question can still be answered from what is there, and that answer is checked as always.
            return null;
        }

        var next = verdict.NextSearch?.Trim() ?? "";
        if (verdict.IsEnough || next.Length == 0)
            return null;

        // A search may use a code that a source mentions, but never one that the model made up.
        if (!ExactValues.Find(next).IsSubsetOf(ExactValues.Find($"{question}\n{text}")))
            return null;

        // The same check as for the first plan, so the next one can't reach more than this user may see.
        return PlanValidator.Check(new QueryPlanDraft(false, next, [], verdict.Sources, ""), next, [], allowed, userProduct: null);
    }
}
