using System.Collections.Concurrent;
using System.Diagnostics;
using Rag.Core.Access;
using Rag.Core.Search;

namespace Rag.Core.Evaluation;

/// <summary>Measures search with questions whose answers are known.</summary>
public sealed class Evaluator(SearchService search, TestQuestions questions, IReadOnlyDictionary<string, UserAccess> users)
{
    /// <summary>Few enough not to exceed Azure's limit on requests.</summary>
    private const int ParallelSearches = 4;

    public async Task<EvaluationReport> RunAsync()
    {
        // Timed one after the other, because searches that run together slow each other down.
        // The first search is left out: it also sets up the connections.
        var times = new List<TimeSpan>();
        await SearchAsync(questions.WithAnswer[0].User, questions.WithAnswer[0].Question, SearchMode.Hybrid);
        foreach (var question in questions.WithAnswer)
        {
            var clock = Stopwatch.StartNew();
            await SearchAsync(question.User, question.Question, SearchMode.Hybrid);
            times.Add(clock.Elapsed);
        }

        // Every question as every user, in every mode. The same results serve all the other measurements.
        var all = new ConcurrentDictionary<(string Question, string User, SearchMode Mode), IReadOnlyList<SearchResult>>();
        var searches =
            from question in questions.WithAnswer.Select(q => q.Question).Concat(questions.WithoutAnswer.Select(q => q.Question)).Distinct()
            from user in users.Keys
            from mode in Enum.GetValues<SearchMode>()
            select (question, user, mode);
        await Parallel.ForEachAsync(searches, new ParallelOptions { MaxDegreeOfParallelism = ParallelSearches }, async (key, _) =>
            all[key] = await SearchAsync(key.user, key.question, key.mode));

        var answers =
            from question in questions.WithAnswer
            from mode in Enum.GetValues<SearchMode>()
            select Rank(question, mode, all[(question.Question, question.User, mode)]);
        var unanswered = questions.WithoutAnswer.Select(question =>
            new UnansweredResult(question, all[(question.Question, question.User, SearchMode.Semantic)].FirstOrDefault()?.Score));

        return new EvaluationReport([.. answers], [.. unanswered], times, CheckAccess(all));
    }

    internal static AnswerRank Rank(AnsweredQuestion question, SearchMode mode, IReadOnlyList<SearchResult> results)
    {
        for (var i = 0; i < results.Count; i++)
        {
            if (question.IsAnsweredBy(results[i].SourceFile, results[i].Text))
                return new AnswerRank(question, mode, i + 1, results[i].Score);
        }
        return new AnswerRank(question, mode, null, null);
    }

    private AccessCheck CheckAccess(IReadOnlyDictionary<(string Question, string User, SearchMode Mode), IReadOnlyList<SearchResult>> all)
    {
        var leaks =
            from search in all
            from result in search.Value
            where !questions.MaySee(search.Key.User, result.SourceFile)
            select $"{search.Key.User} saw {result.SourceFile} ({search.Key.Mode}): {search.Key.Question}";
        return new AccessCheck(all.Count, all.Values.Sum(results => results.Count), [.. leaks.Order()]);
    }

    private Task<IReadOnlyList<SearchResult>> SearchAsync(string user, string question, SearchMode mode) =>
        search.SearchAsync(users[user], new SearchRequest(question, mode));
}
