using Qdrant.Client;
using Rag.Core.Configuration;
using Rag.Core.Embeddings;
using Rag.Core.Evaluation;
using Rag.Core.Search;

namespace Rag.Cli.Commands;

/// <summary>Measures search against the agreed targets.</summary>
internal static class EvaluateCommand
{
    public static async Task<int> RunAsync(ProjectPaths paths, Settings settings, FolderRules rules, QdrantClient qdrant)
    {
        var questions = TestQuestions.Load(paths.TestQuestions);
        await qdrant.HealthAsync();

        var search = new SearchService(qdrant, new Embedder(settings), rules);
        var report = await new Evaluator(search, questions, SimulatedUsers.Load()).RunAsync();

        ShowQuality(report, questions.WithAnswer.Length);
        ShowMinimumScore(report);
        ShowTargets(report, questions.WithAnswer.Length);
        return report is { MeetsQuality: true, MeetsSpeed: true, MeetsAccess: true } ? 0 : 1;
    }

    private static void ShowQuality(EvaluationReport report, int total)
    {
        Console.WriteLine($"Right chunk found, of {total} questions\n");
        Console.WriteLine($"  {"",-10}{"First",7}{"Top 5",7}");
        foreach (var mode in Enum.GetValues<SearchMode>())
            Console.WriteLine($"  {mode,-10}{report.CountInTop(1, mode),7}{report.CountInTop(5, mode),7}");

        Console.WriteLine("\nNot in the top 5");
        var misses = report.Answers.Where(answer => answer.Rank is null).ToList();
        foreach (var miss in misses)
            Console.WriteLine($"  {miss.Mode,-10}{miss.Question.Question}");
        if (misses.Count == 0)
            Console.WriteLine("  None");
    }

    private static void ShowMinimumScore(EvaluationReport report)
    {
        var lowest = report.Answers.Where(answer => answer.Mode == SearchMode.Semantic).Min(answer => answer.Score);
        var silent = report.Unanswered.Count(result => result.BestScore is null);
        Console.WriteLine($"\nMinimum score for semantic search: {SearchService.MinimumScore}");
        Console.WriteLine($"  Lowest score of a right chunk: {lowest:0.000}");
        Console.WriteLine($"  Questions without an answer that return nothing: {silent} of {report.Unanswered.Count}");
        foreach (var result in report.Unanswered.Where(result => result.BestScore is not null))
            Console.WriteLine($"  Returned something, score {result.BestScore:0.000}: {result.Question.Question}");
    }

    private static void ShowTargets(EvaluationReport report, int total)
    {
        Console.WriteLine("\nTargets");
        Show(report.MeetsQuality, $"Quality: hybrid finds {report.CountInTop(5, SearchMode.Hybrid)} of {total} in the top 5 (target {EvaluationReport.QualityTarget:0%})");
        Show(report.MeetsSpeed, $"Speed:   95% of searches within {report.Time95.TotalSeconds:0.00} s (target {EvaluationReport.SpeedTarget.TotalSeconds:0} s)");
        Show(report.MeetsAccess, $"Access:  {report.Access.Leaks.Count} restricted results among {report.Access.Results} from {report.Access.Searches} searches (target 0)");
        foreach (var leak in report.Access.Leaks)
            Console.WriteLine($"          {leak}");
    }

    private static void Show(bool met, string text) => Console.WriteLine($"  {(met ? "Met" : "MISSED"),-8}{text}");
}
