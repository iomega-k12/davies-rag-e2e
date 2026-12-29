using System.Diagnostics;
using Rag.Core.Access;
using Rag.Core.Answering;
using Rag.Core.Context;
using Rag.Core.Reranking;
using Rag.Core.Routing;
using Rag.Core.Search;

namespace Rag.Core.Evaluation;

/// <summary>Compares the order of the results before and after reranking, for questions whose answers are known.</summary>
public sealed class RankingEvaluator(
    PlannedSearch search, IReranker reranker, ContextBuilder context, TestQuestions questions, IReadOnlyDictionary<string, UserAccess> users)
{
    /// <summary>Few enough not to exceed Azure's limit on requests.</summary>
    private const int ParallelSearches = 4;

    public async Task<RankingReport> RunAsync()
    {
        var found = new (string Question, IReadOnlyList<SearchResult> Results)[questions.WithAnswer.Length];
        await Parallel.ForAsync(0, found.Length, new ParallelOptions { MaxDegreeOfParallelism = ParallelSearches }, async (index, cancel) =>
        {
            var question = questions.WithAnswer[index];
            var sources = await search.RunAsync(
                users[question.User], new SearchRequest(question.Question, Limit: AnswerPipeline.Candidates), [], cancel: cancel);
            found[index] = (sources.Question, sources.Documents);
        });

        // One after the other, because the reranker uses several processor cores and would slow itself down.
        var ranked = new List<RankedQuestion>();
        foreach (var (question, (text, results)) in questions.WithAnswer.Zip(found))
        {
            var clock = Stopwatch.StartNew();
            var after = reranker.Rerank(text, results);
            var time = clock.Elapsed;
            var built = await context.BuildAsync(text, after, isRanked: true);
            ranked.Add(new RankedQuestion(
                question.Question, PositionIn(results, question), PositionIn(after, question), PositionIn(built.Chunks, question) is not null,
                built.Tokens, built.Shortened, time));
        }
        return new RankingReport(ranked);
    }

    private static int? PositionIn(IReadOnlyList<SearchResult> results, AnsweredQuestion question)
    {
        for (var i = 0; i < results.Count; i++)
        {
            if (question.IsAnsweredBy(results[i].SourceFile, results[i].Text))
                return i + 1;
        }
        return null;
    }
}
