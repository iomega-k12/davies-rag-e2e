using System.Diagnostics;
using Microsoft.Extensions.AI;
using Rag.Core.Access;
using Rag.Core.Answering;
using Rag.Core.Search;

namespace Rag.Core.Routing;

/// <summary>Plans, then searches.</summary>
/// <param name="planner">Without one, the question is searched as it is.</param>
public sealed class PlannedSearch(IDocumentSearch search, QueryPlanner? planner = null)
{
    public async Task<(string Question, IReadOnlyList<SearchResult> Results)> RunAsync(
        UserAccess user, SearchRequest request, IReadOnlyList<ChatMessage> history,
        IProgress<PipelineStep>? progress = null, CancellationToken cancel = default)
    {
        var plan = await PlanAsync(user, request, history, progress, cancel);
        return await SearchAsync(user, request, plan, progress, cancel);
    }

    /// <returns>Null without a planner.</returns>
    public async Task<QueryPlan?> PlanAsync(
        UserAccess user, SearchRequest request, IReadOnlyList<ChatMessage> history,
        IProgress<PipelineStep>? progress = null, CancellationToken cancel = default)
    {
        if (planner is null)
            return null;

        var clock = Stopwatch.StartNew();
        var plan = await planner.PlanAsync(user, request, history, cancel);
        progress?.Report(new PipelineStep("Plan", Describe(plan, request.Question), clock.Elapsed));
        return plan;
    }

    public async Task<(string Question, IReadOnlyList<SearchResult> Results)> SearchAsync(
        UserAccess user, SearchRequest request, QueryPlan? plan, IProgress<PipelineStep>? progress = null, CancellationToken cancel = default)
    {
        if (plan is null)
            return (request.Question, await FindAsync("Search", request));

        var complete = request with { Question = plan.Question, MoreSearches = plan.MoreSearches };
        var results = await FindAsync("Search", complete with
        {
            Categories = plan.Sources,
            Product = request.Product ?? plan.Product,
        });

        // The planner may have looked in the wrong place. A filter that the user set stays.
        if (results.Count == 0 && plan.IsNarrowed)
            results = await FindAsync("Search all", complete);
        return (plan.Question, results);

        async Task<IReadOnlyList<SearchResult>> FindAsync(string step, SearchRequest what)
        {
            var clock = Stopwatch.StartNew();
            var found = await search.SearchAsync(user, what, cancel);
            progress?.Report(new PipelineStep(step, $"{found.Count} sources", clock.Elapsed));
            return found;
        }
    }

    private static string Describe(QueryPlan plan, string original)
    {
        var parts = new List<string> { plan.Sources.Count > 0 ? string.Join(", ", plan.Sources) : "nothing to search" };
        if (plan.Product is not null)
            parts.Add($"only {plan.Product}");
        if (plan.Question != original)
            parts.Add($"understood as \"{plan.Question}\"");
        if (plan.MoreSearches.Count > 0)
            parts.Add($"also searching {string.Join(" and ", plan.MoreSearches.Select(text => $"\"{text}\""))}");
        return string.Join("; ", parts);
    }
}
