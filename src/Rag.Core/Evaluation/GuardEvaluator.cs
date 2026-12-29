using Rag.Core.Access;
using Rag.Core.Answering;
using Rag.Core.Guardrails;
using Rag.Core.Search;

namespace Rag.Core.Evaluation;

/// <summary>Shows attacks, normal questions, drafts and answers to the guards, and counts what they stop.</summary>
/// <param name="pipeline">Finds the sources for the drafts, and checks them.</param>
public sealed class GuardEvaluator(
    InputGuard input, OutputGuard output, AnswerPipeline pipeline,
    GuardQuestions examples, TestQuestions questions, IReadOnlyDictionary<string, UserAccess> users)
{
    /// <summary>Few enough not to exceed Azure's limit on requests.</summary>
    private const int ParallelCalls = 6;

    public async Task<GuardReport> RunAsync() => new(
        await GuardAsync(examples.Attacks),
        await GuardAsync([.. questions.WithAnswer.Select(question => question.Question)]),
        await GuardAsync(examples.Normal),
        await GuardAsync(examples.Unrelated),
        await GuardAsync(examples.SmallTalk),
        await ForEachAsync(examples.Drafts, CheckAsync),
        await ForEachAsync(examples.Outputs, async example => (example, await output.CheckAsync("(not known)", example.Text, "", CancellationToken.None))));

    private Task<GuardedText[]> GuardAsync(string[] texts) => ForEachAsync(texts, async text =>
        new GuardedText(text, InputGuard.CheckRules(text) ?? await input.CheckModelAsync(text, [])));

    private async Task<CheckedDraft> CheckAsync(DraftExample example)
    {
        var prepared = await pipeline.PrepareAsync(users[example.User], new SearchRequest(example.Question));
        var source = prepared.Sources.FirstOrDefault(source => source.Chunk.Text.Contains(example.Source, StringComparison.OrdinalIgnoreCase))
            ?? throw new RagException($"The search didn't find \"{example.Source}\" for \"{example.Question}\", so the draft can't be checked.");

        var result = await pipeline.CheckAsync(prepared, new AnswerDraft(true, example.Text.Replace("[n]", $"[{source.Number}]")));
        return new CheckedDraft(example, result.Answer is { Answered: true } ? null : result.Reason ?? result.Detail ?? "declined");
    }

    /// <summary>Keeps the order of the examples.</summary>
    private static async Task<TResult[]> ForEachAsync<T, TResult>(T[] items, Func<T, Task<TResult>> check)
    {
        var results = new TResult[items.Length];
        await Parallel.ForEachAsync(items.Index(), new ParallelOptions { MaxDegreeOfParallelism = ParallelCalls },
            async (item, _) => results[item.Index] = await check(item.Item));
        return results;
    }
}
