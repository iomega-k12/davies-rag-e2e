using System.Collections.Concurrent;
using System.Diagnostics;
using Microsoft.Extensions.AI;
using Rag.Core.Access;
using Rag.Core.Configuration;
using Rag.Core.Routing;
using Rag.Core.Search;

namespace Rag.Core.Evaluation;

/// <summary>Measures the planner: the chosen sources, the follow-up questions, and whether search still finds the answers.</summary>
public sealed class RoutingEvaluator(
    QueryPlanner planner, IDocumentSearch search, RoutingQuestions routing, TestQuestions questions,
    FolderRules rules, IReadOnlyDictionary<string, UserAccess> users)
{
    /// <summary>Few enough not to exceed Azure's limit on requests.</summary>
    public const int ParallelQuestions = 4;

    private static readonly ParallelOptions Parallelism = new() { MaxDegreeOfParallelism = ParallelQuestions };

    private readonly ConcurrentBag<TimeSpan> _times = [];
    private readonly ConcurrentBag<string> _leaks = [];

    public async Task<RoutingReport> RunAsync()
    {
        var routed = await RunAllAsync(routing.Routing, async question =>
            new RoutedResult(question.Question, question.Sources, await PlanAsync(question.User, question.Question)));

        var followUps = await RunAllAsync(routing.FollowUps, async question =>
        {
            var plan = await PlanAsync(question.User, question.Question,
                [.. question.Before.Index().Select(message => new ChatMessage(message.Index % 2 == 0 ? ChatRole.User : ChatRole.Assistant, message.Item))]);
            return new RoutedResult($"{question.Before[^2]} > {question.Question}", question.Sources, plan, IsUnderstood(question, plan.Question));
        });

        var planned = new PlannedSearch(search, planner);
        var found = await RunAllAsync(questions.WithAnswer, async question =>
            (await SearchAsync(planned, question.User, question.Question)).Any(result => question.IsAnsweredBy(result.SourceFile, result.Text)));
        await RunAllAsync(routing.Forbidden, async question =>
            (await PlanAsync(question.User, question.Question), await SearchAsync(planned, question.User, question.Question)));

        return new RoutingReport(
            routed, followUps, found.Count,
            [.. questions.WithAnswer.Where((_, index) => !found[index]).Select(question => question.Question)],
            [.. _leaks.Distinct().Order()], [.. _times]);
    }

    internal static bool IsUnderstood(FollowUpQuestion question, string complete) =>
        question.MustSay.All(words => words.Split('|').Any(word => complete.Contains(word, StringComparison.OrdinalIgnoreCase)));

    private async Task<QueryPlan> PlanAsync(string user, string question, IReadOnlyList<ChatMessage>? history = null)
    {
        var clock = Stopwatch.StartNew();
        var plan = await planner.PlanAsync(users[user], new SearchRequest(question), history ?? []);
        _times.Add(clock.Elapsed);

        // Compared with the list in questions.json, not with the access rules, which would prove nothing.
        var allowed = questions.AllowedFolders[user].Select(folder => rules.Get(folder).Category).ToHashSet();
        // The database is no folder, so the list doesn't have it. Requirement: executives only.
        if (users[user].Role == "executive")
            allowed.Add(DocumentSource.CustomerDatabase);
        foreach (var source in plan.Sources.Where(source => !allowed.Contains(source)))
            _leaks.Add($"{user} would search {source}: {question}");
        return plan;
    }

    private async Task<IReadOnlyList<SearchResult>> SearchAsync(PlannedSearch planned, string user, string question)
    {
        var results = (await planned.RunAsync(users[user], new SearchRequest(question), [])).Documents;
        foreach (var result in results.Where(result => !questions.MaySee(user, result.SourceFile)))
            _leaks.Add($"{user} saw {result.SourceFile}: {question}");
        return results;
    }

    /// <summary>Runs a few at a time and keeps the order.</summary>
    private static async Task<IReadOnlyList<TResult>> RunAllAsync<T, TResult>(IReadOnlyList<T> items, Func<T, Task<TResult>> run)
    {
        var results = new TResult[items.Count];
        await Parallel.ForAsync(0, items.Count, Parallelism, async (index, _) => results[index] = await run(items[index]));
        return results;
    }
}
