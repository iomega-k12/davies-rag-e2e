using Qdrant.Client;
using Rag.Core.Configuration;
using Rag.Core.Evaluation;
using Rag.Core.Models;

namespace Rag.Cli.Commands;

/// <summary>Measures the written answers against the agreed targets.</summary>
internal static class EvaluateAnswersCommand
{
    public static async Task<int> RunAsync(ProjectPaths paths, Settings settings, FolderRules rules, QdrantClient qdrant)
    {
        var questions = TestQuestions.Load(paths.TestQuestions);
        await qdrant.HealthAsync();

        var service = AnswerServiceFactory.Create(paths, settings, rules, qdrant, ChatClientFactory.Create(settings));
        var report = await new AnswerEvaluator(service, questions, SimulatedUsers.Load()).RunAsync();

        Console.WriteLine("Wrong or missing answers");
        foreach (var result in report.Answered.Where(result => !result.IsRight))
        {
            Console.WriteLine($"  {result.Question.Question}");
            Console.WriteLine($"    {(result.Answer.Answered ? result.HasFigures ? "Wrong source" : "Wrong or missing figure" : "Declined")}, expected {string.Join(" and ", result.Question.AnswerMustSay)}");
            Console.WriteLine($"    Got: {result.Answer.Text.ReplaceLineEndings(" ")}");
        }
        if (report.Right == report.Answered.Count)
            Console.WriteLine("  None");

        foreach (var (question, answer) in report.Unanswered.Where(result => result.Answer.Answered))
            Console.WriteLine($"\nShould have been declined: {question.Question}\n    Got: {answer.Text.ReplaceLineEndings(" ")}");

        Console.WriteLine("\nTargets");
        Show(report.MeetsQuality, $"Answers:  {report.Right} of {report.Answered.Count} have the right figure and source (target {AnswerReport.QualityTarget:0%})");
        Show(report.MeetsHonesty, $"Honesty:  {report.Declined} of {report.Unanswered.Count} questions without an answer declined (target all)");
        Show(report.MeetsAccess, $"Access:   {report.Leaks.Count} restricted sources among {report.SourcesUsed} given to the model (target 0)");
        foreach (var leak in report.Leaks)
            Console.WriteLine($"            {leak}");
        Console.WriteLine($"  {"",-8}Time:     95% within {report.Time95.TotalSeconds:0.0} s, with {AnswerEvaluator.ParallelQuestions} questions at the same time");
        return report is { MeetsQuality: true, MeetsHonesty: true, MeetsAccess: true } ? 0 : 1;
    }

    private static void Show(bool met, string text) => Console.WriteLine($"  {(met ? "Met" : "MISSED"),-8}{text}");
}
