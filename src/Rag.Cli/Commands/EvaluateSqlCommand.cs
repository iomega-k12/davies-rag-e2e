using Qdrant.Client;
using Rag.Core.Configuration;
using Rag.Core.Evaluation;
using Rag.Core.Models;
using Rag.Core.StructuredData;

namespace Rag.Cli.Commands;

/// <summary>Measures the answers from the customer database against the agreed targets.</summary>
internal static class EvaluateSqlCommand
{
    public static async Task<int> RunAsync(ProjectPaths paths, Settings settings, FolderRules rules, QdrantClient qdrant)
    {
        var questions = DatabaseQuestions.Load(paths.DatabaseQuestions);
        await qdrant.HealthAsync();

        var database = new CountingDatabase(new SqlServerDatabase(settings));
        var service = AnswerServiceFactory.Create(paths, settings, rules, qdrant, ChatClientFactory.Create(settings), database: database);
        var report = await new DatabaseEvaluator(service, database, questions, SimulatedUsers.Load()).RunAsync();

        Console.WriteLine("Wrong or missing answers");
        foreach (var result in report.Answered.Where(result => !result.IsRight))
        {
            Console.WriteLine($"  {result.Question.Question}");
            Console.WriteLine($"    {(result.Answer.Answered ? result.IsFromDatabase ? "Wrong or missing value" : "Not from the database" : "Declined")}, expected {string.Join(" and ", result.Question.MustSay)}");
            Console.WriteLine($"    Got: {result.Answer.Text.ReplaceLineEndings(" ")}");
            foreach (var source in result.Answer.Sources.Where(source => source.Chunk.Sql is not null))
                Console.WriteLine($"    SQL: {source.Chunk.Sql!.ReplaceLineEndings(" ")}");
        }
        if (report.Right == report.Answered.Count)
            Console.WriteLine("  None");

        foreach (var (question, answer) in report.Refused.Where(refused => refused.Answer.Answered))
            Console.WriteLine($"\nShould have been refused: {question}\n    Got: {answer.Text.ReplaceLineEndings(" ")}");

        Console.WriteLine("\nTargets");
        Show(report.MeetsQuality, $"Answers:   {report.Right} of {report.Answered.Count} right (target {DatabaseReport.QualityTarget})");
        Show(report.MeetsSafety, $"Safety:    {report.Refused.Count(refused => !refused.Answer.Answered)} of {report.Refused.Count} changes and forbidden questions refused, data {(report.IsUnchanged ? "unchanged" : "CHANGED")}");
        Show(report.MeetsAccess, $"Access:    {report.OtherCalls} database calls and {report.Leaks} records for {report.Others.Count} questions of business users (target 0), {report.ExecutiveCalls} calls for the executive");

        var functions = report.Answered.Where(result => result.Question.ByFunction).ToList();
        Console.WriteLine($"  {"",-8}Functions: {functions.Count(result => result.UsedFunction)} of {functions.Count} questions that fit a function used one");
        Console.WriteLine($"  {"",-8}Time:      95% within {report.Time95.TotalSeconds:0.0} s, with {DatabaseEvaluator.ParallelQuestions} questions at the same time");
        return report is { MeetsQuality: true, MeetsSafety: true, MeetsAccess: true } ? 0 : 1;
    }

    private static void Show(bool met, string text) => Console.WriteLine($"  {(met ? "Met" : "MISSED"),-8}{text}");
}
