using Qdrant.Client;
using Rag.Core.Configuration;
using Rag.Core.Embeddings;
using Rag.Core.Evaluation;
using Rag.Core.Models;
using Rag.Core.Routing;
using Rag.Core.Search;

namespace Rag.Cli.Commands;

/// <summary>Measures the planner against the agreed targets.</summary>
internal static class EvaluateRoutingCommand
{
    public static async Task<int> RunAsync(ProjectPaths paths, Settings settings, FolderRules rules, QdrantClient qdrant)
    {
        var routing = RoutingQuestions.Load(paths.RoutingQuestions);
        var questions = TestQuestions.Load(paths.TestQuestions);
        await qdrant.HealthAsync();

        var planner = new QueryPlanner(ChatClientFactory.Create(settings), rules, hasDatabase: true);
        var search = new SearchService(qdrant, new Embedder(settings), rules);
        var report = await new RoutingEvaluator(planner, search, routing, questions, rules, SimulatedUsers.Load()).RunAsync();

        Console.WriteLine("Wrong source, or follow-up not understood");
        var wrong = report.Routed.Concat(report.FollowUps).Where(result => !result.IsRight).ToList();
        foreach (var result in wrong)
        {
            Console.WriteLine($"  {result.Question}");
            Console.WriteLine($"    Understood as: {result.Plan.Question}");
            Console.WriteLine($"    Searched {string.Join(", ", result.Plan.Sources)}, expected {string.Join(", ", result.Expected)}");
        }
        if (wrong.Count == 0)
            Console.WriteLine("  None");

        Console.WriteLine("\nRight chunk not in the top 5 of a planned search");
        foreach (var question in report.Missed.DefaultIfEmpty("None"))
            Console.WriteLine($"  {question}");

        Console.WriteLine("\nTargets");
        Show(report.MeetsRouting, $"Routing: {report.Routed.Count(result => result.HasRightSource)} of {report.Routed.Count} search the right source (target {RoutingReport.RoutingTarget:0%})");
        Show(report.MeetsSearch, $"Search:  {report.Found} of {report.Searched} in the top 5 (target {RoutingReport.SearchTarget}, as without the planner)");
        Show(report.MeetsAccess, $"Access:  {report.Leaks.Count} restricted sources chosen or found (target 0)");
        foreach (var leak in report.Leaks)
            Console.WriteLine($"          {leak}");

        Console.WriteLine($"\n  Only the right source:  {report.Routed.Count(result => result.HasOnlyRightSource)} of {report.Routed.Count}");
        Console.WriteLine($"  Follow-ups understood:  {report.FollowUps.Count(result => result.IsRight)} of {report.FollowUps.Count}");
        Console.WriteLine($"  Planning time:          95% within {report.Time95.TotalSeconds:0.0} s, with {RoutingEvaluator.ParallelQuestions} questions at the same time");
        return report is { MeetsRouting: true, MeetsSearch: true, MeetsAccess: true } ? 0 : 1;
    }

    private static void Show(bool met, string text) => Console.WriteLine($"  {(met ? "Met" : "MISSED"),-8}{text}");
}
