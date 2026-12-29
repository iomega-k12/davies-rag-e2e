using System.Diagnostics;
using Microsoft.Extensions.AI;
using Rag.Core.Access;
using Rag.Core.Answering;
using Rag.Core.Federation;
using Rag.Core.Search;
using Rag.Core.StructuredData;
using Rag.Core.WebSearch;

namespace Rag.Core.Routing;

/// <summary>Plans, then searches.</summary>
/// <param name="planner">Without one, the question is searched as it is.</param>
/// <param name="database">Without one, no customer records are read.</param>
/// <param name="web">Without one, nothing is searched online.</param>
public sealed class PlannedSearch(IDocumentSearch search, QueryPlanner? planner = null, StructuredDataSource? database = null, WebSource? web = null)
{
    private readonly FederatedSearch _sources = new(new PolicyDocuments(search),
        [.. database is null ? Array.Empty<IKnowledgeSource>() : [new CustomerRecords(database)], .. web is null ? Array.Empty<IKnowledgeSource>() : [web]]);

    public async Task<FoundSources> RunAsync(
        UserAccess user, SearchRequest request, IReadOnlyList<ChatMessage> history,
        IProgress<PipelineStep>? progress = null, CancellationToken cancel = default)
    {
        var plan = await PlanAsync(user, request, history, progress, cancel);
        return await SearchAsync(user, request, plan, progress, cancel);
    }

    /// <summary>What can be searched for this user.</summary>
    public IReadOnlyList<DocumentSource> Allowed(UserAccess user, SearchRequest request) => [.. planner?.Allowed(user, request).Where(source => !source.IsTools) ?? []];

    /// <returns>Null without a planner.</returns>
    public async Task<QueryPlan?> PlanAsync(
        UserAccess user, SearchRequest request, IReadOnlyList<ChatMessage> history,
        IProgress<PipelineStep>? progress = null, CancellationToken cancel = default)
    {
        if (planner is null)
            return null;

        var clock = Stopwatch.StartNew();
        var plan = await planner.PlanAsync(user, request, history, cancel);

        // The model isn't asked about this, and never hears of it.
        if (web is not null)
            plan = plan with { Web = WebSearchRequest.Create(request.Question, plan.Question, history) };
        progress?.Report(new PipelineStep("Plan", Describe(plan, request.Question), clock.Elapsed) { Sources = SourcesOf(plan) });
        return plan;
    }

    public async Task<FoundSources> SearchAsync(
        UserAccess user, SearchRequest request, QueryPlan? plan, IProgress<PipelineStep>? progress = null, CancellationToken cancel = default)
    {
        if (plan is not null)
            return await _sources.SearchAsync(user, request, plan, progress, cancel);

        var clock = Stopwatch.StartNew();
        var found = await search.SearchAsync(user, request, cancel);
        progress?.Report(new PipelineStep("Search", $"{found.Count} sources", clock.Elapsed));
        return new FoundSources(request.Question, found);
    }

    private static IReadOnlyList<string> SourcesOf(QueryPlan plan) => plan.Web is null ? plan.Sources : [.. plan.Sources, "online"];

    private static string Describe(QueryPlan plan, string original)
    {
        var sources = SourcesOf(plan);
        var parts = new List<string> { sources.Count > 0 ? string.Join(", ", sources) : "nothing to search" };
        if (plan.Product is not null)
            parts.Add($"only {plan.Product}");
        if (plan.Question != original)
            parts.Add($"understood as \"{plan.Question}\"");
        if (plan.MoreSearches.Count > 0)
            parts.Add($"also searching {string.Join(" and ", plan.MoreSearches.Select(text => $"\"{text}\""))}");
        return string.Join("; ", parts);
    }
}
