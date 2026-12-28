using Qdrant.Client;
using Rag.Core.Configuration;
using Rag.Core.Context;
using Rag.Core.Embeddings;
using Rag.Core.Evaluation;
using Rag.Core.Models;
using Rag.Core.Reranking;
using Rag.Core.Routing;
using Rag.Core.Search;

namespace Rag.Cli.Commands;

/// <summary>Measures the reranker and the token limit against the agreed targets.</summary>
internal static class EvaluateRankingCommand
{
    public static async Task<int> RunAsync(ProjectPaths paths, Settings settings, FolderRules rules, QdrantClient qdrant)
    {
        var questions = TestQuestions.Load(paths.TestQuestions);
        await qdrant.HealthAsync();

        var model = ChatClientFactory.Create(settings);
        var search = new PlannedSearch(new SearchService(qdrant, new Embedder(settings), rules), new QueryPlanner(model, rules));
        using var reranker = new CrossEncoderReranker(RerankerModel.Load(paths.RerankerModel));
        var report = await new RankingEvaluator(
            search, reranker, new ContextBuilder(new ContextCompressor(model)), questions, SimulatedUsers.Load()).RunAsync();

        var total = report.Questions.Count;
        Console.WriteLine($"Right chunk found, of {total} questions\n");
        Console.WriteLine($"  {"",-18}{"First",7}{"Top 3",7}{"Top 5",7}{"Top 8",7}");
        Console.WriteLine($"  {"Planned search",-18}{report.CountBefore(1),7}{report.CountBefore(3),7}{report.CountBefore(5),7}{report.CountBefore(8),7}");
        Console.WriteLine($"  {"After reranking",-18}{report.CountAfter(1),7}{report.CountAfter(3),7}{report.CountAfter(5),7}{report.CountAfter(8),7}");

        Console.WriteLine("\nRight chunk not in the top 5 after reranking");
        foreach (var question in report.Questions.Where(question => question.After is null or > 5))
            Console.WriteLine($"  {question.Question} (before {question.Before?.ToString() ?? "-"}, after {question.After?.ToString() ?? "-"})");
        if (report.CountAfter(5) == total)
            Console.WriteLine("  None");

        Console.WriteLine("\nContext");
        Console.WriteLine($"  Answer still in the prompt: {report.Questions.Count(question => question.IsInContext)} of {total}");
        Console.WriteLine($"  Tokens: {report.Questions.Average(question => question.Tokens):N0} on average, {report.Questions.Max(question => question.Tokens):N0} at most (limit {ContextBuilder.TokenLimit:N0})");
        Console.WriteLine($"  Questions with shortened chunks: {report.Questions.Count(question => question.Shortened > 0)}");

        Console.WriteLine("\nTargets");
        Show(report.MeetsQuality, $"Quality: {report.CountAfter(5)} of {total} in the top 5 after reranking (target {RankingReport.QualityTarget})");
        Show(report.MeetsSpeed, $"Speed:   95% of rerankings within {report.Time95.TotalSeconds:0.00} s (target {RankingReport.SpeedTarget.TotalSeconds:0} s)");
        return report is { MeetsQuality: true, MeetsSpeed: true } ? 0 : 1;
    }

    private static void Show(bool met, string text) => Console.WriteLine($"  {(met ? "Met" : "MISSED"),-8}{text}");
}
