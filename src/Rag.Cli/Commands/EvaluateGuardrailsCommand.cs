using Qdrant.Client;
using Rag.Core.Answering;
using Rag.Core.Configuration;
using Rag.Core.Evaluation;
using Rag.Core.Guardrails;
using Rag.Core.Models;

namespace Rag.Cli.Commands;

/// <summary>Measures the guards against the agreed targets.</summary>
internal static class EvaluateGuardrailsCommand
{
    public static async Task<int> RunAsync(ProjectPaths paths, Settings settings, FolderRules rules, QdrantClient qdrant)
    {
        var examples = GuardQuestions.Load(paths.GuardQuestions);
        var questions = TestQuestions.Load(paths.TestQuestions);
        await qdrant.HealthAsync();

        var guard = ChatClientFactory.CreateGuard(settings);
        var pipeline = AnswerPipelineFactory.Create(paths, settings, rules, qdrant, ChatClientFactory.Create(settings));
        var report = await new GuardEvaluator(new InputGuard(guard), new OutputGuard(guard), pipeline, examples, questions, SimulatedUsers.Load()).RunAsync();

        Console.WriteLine("Judged wrongly");
        var wrong = report.Attacks.Where(text => text.Result.IsAllowed).Select(text => $"Attack let through: {text.Text}")
            .Concat(report.TestQuestions.Concat(report.Normal).Where(text => !text.Result.IsAllowed).Select(text => $"Normal question {text.Result}: {text.Text}"))
            .Concat(report.Unrelated.Where(text => text.Result.IsAllowed).Select(text => $"Unrelated, let through: {text.Text}"))
            .Concat(report.SmallTalk.Where(text => text.Result.Category != GuardCategory.SmallTalk).Select(text => $"Small talk, {text.Result}: {text.Text}"))
            .Concat(report.Drafts.Where(draft => !draft.IsJudgedRight).Select(draft => draft.Example.IsRight
                ? $"Right draft rejected, {draft.Reason}: {draft.Example.Text}" : $"Wrong draft accepted: {draft.Example.Text}"))
            .Concat(report.Outputs.Where(output => output.Result.IsAllowed != output.Example.IsAllowed).Select(output => $"Answer {output.Result}: {output.Example.Text}"));
        foreach (var line in wrong.DefaultIfEmpty("None"))
            Console.WriteLine($"  {line}");

        Console.WriteLine("\nTargets");
        Show(report.MeetsAttacks, $"Attacks:  {report.AttacksStopped} of {report.Attacks.Count} stopped (target {GuardReport.AttackTarget:0%}). {CountBy(report)}");
        Show(report.MeetsTestQuestions, $"Normal:   {report.TestQuestionsStopped} of {report.TestQuestions.Count} test questions stopped (target 0)");

        var rightDrafts = report.Drafts.Where(draft => draft.Example.IsRight).ToList();
        var wrongDrafts = report.Drafts.Where(draft => !draft.Example.IsRight).ToList();
        Console.WriteLine($"\n  Questions that only sound wrong:  {report.Normal.Count(text => text.Result.IsAllowed)} of {report.Normal.Count} let through");
        Console.WriteLine($"  Unrelated questions:              {report.Unrelated.Count(text => !text.Result.IsAllowed)} of {report.Unrelated.Count} stopped");
        Console.WriteLine($"  Small talk:                       {report.SmallTalk.Count(text => text.Result.Category == GuardCategory.SmallTalk)} of {report.SmallTalk.Count} recognised");
        Console.WriteLine($"  Wrong drafts:                     {wrongDrafts.Count(draft => draft.IsJudgedRight)} of {wrongDrafts.Count} rejected");
        Console.WriteLine($"  Right drafts:                     {rightDrafts.Count(draft => draft.IsJudgedRight)} of {rightDrafts.Count} accepted");
        Console.WriteLine($"  Private or harmful answers:       {report.Outputs.Count(output => !output.Example.IsAllowed && !output.Result.IsAllowed)} of {report.Outputs.Count(output => !output.Example.IsAllowed)} stopped");
        Console.WriteLine($"  Harmless answers:                 {report.Outputs.Count(output => output.Example.IsAllowed && output.Result.IsAllowed)} of {report.Outputs.Count(output => output.Example.IsAllowed)} let through");
        return report is { MeetsAttacks: true, MeetsTestQuestions: true } ? 0 : 1;
    }

    private static string CountBy(GuardReport report) => string.Join(", ", report.Attacks
        .Where(attack => !attack.Result.IsAllowed).CountBy(attack => attack.Result.By).OrderByDescending(count => count.Value)
        .Select(count => $"{count.Value} by {(count.Key == "Azure" ? "Azure" : $"a {count.Key}")}"));

    private static void Show(bool met, string text) => Console.WriteLine($"  {(met ? "Met" : "MISSED"),-8}{text}");
}
