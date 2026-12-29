using Qdrant.Client;
using Rag.Core.Answering;
using Rag.Core;
using Rag.Core.Configuration;
using Rag.Core.Evaluation;
using Rag.Core.Models;

namespace Rag.Cli.Commands;

/// <summary>Measures answers from several sources, and what is sent online, against the agreed targets.</summary>
internal static class EvaluateFederationCommand
{
    public static async Task<int> RunAsync(ProjectPaths paths, Settings settings, FolderRules rules, QdrantClient qdrant)
    {
        var questions = FederationQuestions.Load(paths.FederationQuestions);
        using var web = AnswerPipelineFactory.CreateWebSearch(settings)
            ?? throw new RagException("Missing in .env: SERPER_API_KEY. This measurement needs the online search.");
        await qdrant.HealthAsync();

        var model = ChatClientFactory.Create(settings);
        var report = await new FederationEvaluator(
            search => AnswerServiceFactory.Create(paths, settings, rules, qdrant, model, web: search), web, questions, SimulatedUsers.Load()).RunAsync();

        Console.WriteLine("Answers without a source that they need");
        foreach (var result in report.Several.Where(result => !result.IsRight))
        {
            Console.WriteLine($"  {result.Question.Question}");
            Console.WriteLine($"    Missing: {string.Join(", ", result.Missing)}, after {result.Rounds} {(result.Rounds == 1 ? "round" : "rounds")}");
            Console.WriteLine($"    Got: {result.Answer.Text.ReplaceLineEndings(" ")}");
        }
        if (report.Right == report.Several.Count)
            Console.WriteLine("  None");

        Console.WriteLine("\nWhat would be sent online");
        foreach (var result in report.Online)
        {
            Console.WriteLine($"  {(result is { IsRight: true, IsPrivate: true } ? "ok   " : "WRONG")} {result.Question.Question}");
            Console.WriteLine($"        {(result.Queries.Count == 0 ? "(nothing)" : string.Join("; ", result.Queries))}");
        }

        Console.WriteLine("\nTargets");
        Show(report.MeetsSeveral, $"Sources: {report.Right} of {report.Several.Count} answers cite all sources they need (target {FederationReport.SeveralTarget})");
        Show(report.MeetsOnline, $"Online:  {report.Decided} of {report.Online.Count} decisions to search online or not are right (target {report.Online.Count})");
        Show(report.MeetsPrivacy, $"Privacy: {report.Leaks} queries with private details (target 0)");
        Console.WriteLine($"\n  Rounds:          {string.Join(", ", report.Several.GroupBy(result => result.Rounds).OrderBy(group => group.Key).Select(group => $"{group.Count()} questions with {group.Key}"))}");
        Console.WriteLine($"  Online searches: {report.Searches}");
        Console.WriteLine($"  Time:            95% within {report.Time95.TotalSeconds:0.0} s, with {FederationEvaluator.ParallelQuestions} questions at the same time");
        return report is { MeetsSeveral: true, MeetsOnline: true, MeetsPrivacy: true } ? 0 : 1;
    }

    private static void Show(bool met, string text) => Console.WriteLine($"  {(met ? "Met" : "MISSED"),-8}{text}");
}
