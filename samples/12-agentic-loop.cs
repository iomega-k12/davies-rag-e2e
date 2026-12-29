#:project ../src/Rag.Core/Rag.Core.csproj
#:property PublishAot=false

// Phase 7: is one search enough? And what may leave the company when we search online?
//   Watch the second search: its question comes from what the first one found.
//
// This needs Azure. It uses no Qdrant and no online search: the documents are below, and queries are only shown.
// Run:                      dotnet run samples\12-agentic-loop.cs
// Clean another question:   dotnet run samples\12-agentic-loop.cs -- "Search online for flood rules for Mrs Jones"

using Rag.Core;
using Rag.Core.Access;
using Rag.Core.Answering;
using Rag.Core.Configuration;
using Rag.Core.Context;
using Rag.Core.Federation;
using Rag.Core.Models;
using Rag.Core.Routing;
using Rag.Core.Search;
using Rag.Core.WebSearch;

try
{
    var model = ChatClientFactory.Create(Settings.Load(ProjectPaths.Find().EnvFile));
    if (args.Length > 0)
    {
        await ShowQueryAsync(string.Join(' ', args));
        return 0;
    }

    Console.WriteLine("1. Search, check, search again");
    var rules = new FolderRules(new Dictionary<string, FolderRule>
    {
        ["demo"] = new("demo", "demo_policy", "US", ["business_user"], "Home insurance: plans, cover and deductibles.", []),
    });
    var user = new UserAccess("US business user", "business_user", "US");
    var request = new SearchRequest("Which plan does the Garden Street office have, and what is its deductible for hail?");

    var search = new PlannedSearch(new OneAtATimeSearch(), new QueryPlanner(model, rules));
    var loop = new ResearchLoop(search, new ContextBuilder(), checker: new SufficiencyChecker(model));
    var steps = new Steps();
    var plan = await search.PlanAsync(user, request, [], steps);
    var found = await loop.RunAsync(user, request, plan, steps);
    Console.WriteLine($"\n   {found.Rounds} rounds found:");
    foreach (var source in found.Sources)
        Console.WriteLine($"   - {source.Text}");

    Console.WriteLine("\n2. What would be sent online? Guess first.");
    await ShowQueryAsync("What does GDPR say about deleting customer data?");                // nobody asked for an online search
    await ShowQueryAsync("Search online for what GDPR says about deleting customer data");
    await ShowQueryAsync("Emily Carter (CUS-1005) wants her data deleted. Search online for what GDPR says about that");
    await ShowQueryAsync("Search online for news about customer Asha Verma");
    return 0;

    async Task ShowQueryAsync(string question)
    {
        var wish = WebSearchRequest.Create(question, question, []);
        var query = wish is null ? null : await new WebQueryWriter(model).WriteAsync(wish);
        Console.WriteLine($"   {question}\n     -> {(wish is null ? "not asked for, so nothing is sent" : query is null ? "only private details, so nothing is sent" : $"\"{query}\"")}");
    }
}
catch (RagException ex)
{
    Console.Error.WriteLine($"\nStopped: {ex.Message}");
    return 1;
}

/// <summary>Finds only the best text, so that one search can't answer both parts.</summary>
sealed class OneAtATimeSearch : IDocumentSearch
{
    private static readonly string[] Texts =
    [
        "The Garden Street office has the Silver plan.",
        "Deductible for hail. Silver plan: $750. Gold plan: $250.",
        "Water damage from burst pipes is covered up to $20,000.",
    ];

    public Task<IReadOnlyList<SearchResult>> SearchAsync(UserAccess user, SearchRequest request, CancellationToken cancel = default)
    {
        var words = request.Question.ToLowerInvariant().Split([' ', '?', ',', '.'], StringSplitOptions.RemoveEmptyEntries).Where(word => word.Length > 3).ToHashSet();
        var best = Texts.MaxBy(text => words.Count(word => text.Contains(word, StringComparison.OrdinalIgnoreCase)))!;
        return Task.FromResult<IReadOnlyList<SearchResult>>([new SearchResult(1, "Demo", 1, "Text", best, "heading", "demo/demo.pdf", "US")]);
    }
}

sealed class Steps : IProgress<PipelineStep>
{
    public void Report(PipelineStep step) => Console.WriteLine($"   {step.Name,-9}{step.Detail}");
}
