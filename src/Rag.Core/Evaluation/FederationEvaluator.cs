using System.Collections.Concurrent;
using System.Diagnostics;
using Rag.Core.Access;
using Rag.Core.Answering;
using Rag.Core.Search;
using Rag.Core.WebSearch;

namespace Rag.Core.Evaluation;

/// <summary>Asks questions that need several sources, and checks what would leave the company.</summary>
/// <param name="create">Builds the answer service around an online search.</param>
/// <param name="web">Used for the questions that need a website.</param>
public sealed class FederationEvaluator(
    Func<IWebSearch, AnswerService> create, IWebSearch web, FederationQuestions questions, IReadOnlyDictionary<string, UserAccess> users)
{
    /// <summary>Few enough not to exceed Azure's limit on requests.</summary>
    public const int ParallelQuestions = 5;

    private readonly ConcurrentBag<TimeSpan> _times = [];

    public async Task<FederationReport> RunAsync()
    {
        var real = new RecordingWebSearch(web);
        var service = create(real);
        var several = await RunAllAsync(questions.Several, async question =>
        {
            var clock = Stopwatch.StartNew();
            var rounds = 0;
            var answer = await service.AskAsync(users[question.User], new SearchRequest(question.Question), onPrepared: prepared => rounds = prepared.Rounds);
            _times.Add(clock.Elapsed);
            return new SeveralSourcesResult(question, answer, rounds);
        });

        // These are about the decision and the query. Nothing is sent, so private details can't leak while measuring.
        var online = await RunAllAsync(questions.Online, async question =>
        {
            var recorder = new RecordingWebSearch(null);
            await create(recorder).AskAsync(users[question.User], new SearchRequest(question.Question));
            return new OnlineResult(question, recorder.Queries);
        });
        return new FederationReport(several, online, real.Queries.Count, [.. _times]);
    }

    /// <summary>Runs a few at a time and keeps the order.</summary>
    private static async Task<IReadOnlyList<TResult>> RunAllAsync<T, TResult>(IReadOnlyList<T> items, Func<T, Task<TResult>> run)
    {
        var results = new TResult[items.Count];
        await Parallel.ForAsync(0, items.Count, new ParallelOptions { MaxDegreeOfParallelism = ParallelQuestions }, async (index, _) => results[index] = await run(items[index]));
        return results;
    }
}
