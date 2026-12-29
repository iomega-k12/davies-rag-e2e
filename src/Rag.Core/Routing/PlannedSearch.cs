using System.Diagnostics;
using Microsoft.Extensions.AI;
using Rag.Core.Access;
using Rag.Core.Answering;
using Rag.Core.Search;
using Rag.Core.StructuredData;

namespace Rag.Core.Routing;

/// <summary>Plans, then searches.</summary>
/// <param name="planner">Without one, the question is searched as it is.</param>
/// <param name="database">Without one, only documents are searched.</param>
public sealed class PlannedSearch(IDocumentSearch search, QueryPlanner? planner = null, StructuredDataSource? database = null)
{
    public async Task<FoundSources> RunAsync(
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

    /// <summary>Searches the documents and asks the database, both at the same time.</summary>
    public async Task<FoundSources> SearchAsync(
        UserAccess user, SearchRequest request, QueryPlan? plan, IProgress<PipelineStep>? progress = null, CancellationToken cancel = default)
    {
        if (plan is null)
            return new FoundSources(request.Question, await FindAsync("Search", request));

        var complete = request with { Question = plan.Question, MoreSearches = plan.MoreSearches };
        var asking = database is not null && plan.UsesDatabase
            ? AskDatabaseAsync(database, user, plan, progress, cancel)
            : Task.FromResult<DatabaseLookup?>(null);
        var searching = plan.Documents.Count > 0
            ? FindAsync("Search", complete with { Categories = plan.Documents, Product = request.Product ?? plan.Product })
            : Task.FromResult<IReadOnlyList<SearchResult>>([]);
        await Task.WhenAll(asking, searching);
        var (records, results) = (await asking, await searching);

        // The planner may have looked in the wrong place. A filter that the user set stays.
        if (results.Count == 0 && plan.IsNarrowed && records is not { Outcome: DatabaseOutcome.Found or DatabaseOutcome.ChangeRefused })
            results = await FindAsync("Search all", complete);
        return new FoundSources(plan.Question, results, records);

        async Task<IReadOnlyList<SearchResult>> FindAsync(string step, SearchRequest what)
        {
            var clock = Stopwatch.StartNew();
            var found = await search.SearchAsync(user, what, cancel);
            progress?.Report(new PipelineStep(step, $"{found.Count} sources", clock.Elapsed));
            return found;
        }
    }

    /// <summary>If documents were chosen too, they still answer their part. Alone, a database that is down is an error: "not found" would be wrong.</summary>
    private static async Task<DatabaseLookup?> AskDatabaseAsync(
        StructuredDataSource database, UserAccess user, QueryPlan plan, IProgress<PipelineStep>? progress, CancellationToken cancel)
    {
        var clock = Stopwatch.StartNew();
        try
        {
            var found = await database.FindAsync(user, plan.Question, cancel);
            progress?.Report(new PipelineStep("Database", found.Detail, clock.Elapsed));
            return found;
        }
        catch (RagException) when (plan.Documents.Count > 0)
        {
            progress?.Report(new PipelineStep("Database", "not available, so its part is missing", clock.Elapsed));
            return null;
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
