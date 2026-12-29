using System.Diagnostics;
using Rag.Core.Access;
using Rag.Core.Answering;
using Rag.Core.Context;
using Rag.Core.Reranking;
using Rag.Core.Routing;
using Rag.Core.Search;

namespace Rag.Core.Federation;

/// <summary>Searches, looks at the results, and searches again if something is missing. This is what makes the system "agentic".</summary>
/// <remarks>A model proposes the next search. Code sets the limits: the number of rounds, no search twice, and only what the user may see.</remarks>
/// <param name="reranker">Without one, the order of the search stays.</param>
/// <param name="checker">Without one, there is a single round.</param>
public sealed class ResearchLoop(PlannedSearch search, ContextBuilder context, IReranker? reranker = null, SufficiencyChecker? checker = null)
{
    public const int MaximumRounds = 3;

    /// <summary>What each later round adds. Guaranteed, because next to the first round's text it would lose: it is about another part of the question.</summary>
    private const int ChunksPerRound = 3;

    public PlannedSearch Search => search;

    public async Task<ResearchResult> RunAsync(
        UserAccess user, SearchRequest request, QueryPlan? plan, IProgress<PipelineStep>? progress = null, CancellationToken cancel = default)
    {
        var found = await search.SearchAsync(user, request, plan, progress, cancel);
        var question = found.Question;
        if (found.ChangeRefused)
            return new ResearchResult(question, []) { ChangeRefused = true };

        var candidates = QuestionScope.Narrow(question, found.Documents);
        var ranked = await RankAsync(question, candidates, progress, cancel);
        IReadOnlyList<RankedChunk> ranking = reranker is null ? [] : [.. ranked.Select(chunk => new RankedChunk(PositionOf(chunk, candidates), chunk))];

        List<SearchResult> records = [.. found.Records], documents = [];
        if (ranked.Count > 0)
        {
            var clock = Stopwatch.StartNew();
            var built = await context.BuildAsync(question, ranked, isRanked: reranker is not null, cancel);
            progress?.Report(new PipelineStep("Fit", Describe(built), clock.Elapsed));
            documents.AddRange(built.Chunks);
        }

        // Rows are right or wrong, not more or less relevant. So they aren't reranked, never shortened, and come first.
        // Websites come last, so that they never push out what our own documents say.
        IReadOnlyList<SearchResult> All() => [.. records, .. documents, .. found.Pages];

        var notes = found.Notes.ToList();
        var usedLiveData = plan is { UsesDatabase: true } or { Web: not null };
        var rounds = 1;
        if (plan is not null && checker is not null)
        {
            var allowed = search.Allowed(user, request);
            List<string> searched = [question];
            HashSet<string> done = [Key(plan)];
            while (rounds < MaximumRounds)
            {
                var clock = Stopwatch.StartNew();
                var next = await checker.FindNextAsync(question, Number(All()), searched, allowed, cancel);
                var isDown = next is not null && found.Unavailable.Any(source => source.IsChosen(next));
                var isNew = next is not null && !isDown && done.Add(Key(next));
                progress?.Report(new PipelineStep("Enough?", next is null ? "yes, or nothing more to search" : isNew
                    ? $"no, round {rounds + 1}: \"{next.Question}\" in {string.Join(", ", next.Sources)}" : isDown ? "no, but the source for the rest isn't available" : "no, but the next search would be the same", clock.Elapsed));
                if (!isNew)
                    break;

                rounds++;
                searched.Add(next!.Question);
                usedLiveData |= next.UsesDatabase;
                if (!await AddAsync(next))
                    break;
            }
        }
        return new ResearchResult(question, All())
        {
            Ranking = ranking, Notes = [.. notes.Distinct()], UsedLiveData = usedLiveData, Rounds = rounds,
        };

        // False if the round found nothing new. Then another one won't either.
        async Task<bool> AddAsync(QueryPlan next)
        {
            FoundSources more;
            try
            {
                more = await search.SearchAsync(user, request, next, progress, cancel);
            }
            catch (Exception) when (!cancel.IsCancellationRequested)
            {
                // The first round worked, so its results still count.
                notes.Add("A second search didn't work, so a part of the answer may be missing.");
                return false;
            }
            notes.AddRange(more.Notes);

            // The region and edition in the user's own words still count, whatever the model asked for.
            var ranked = await RankAsync(next.Question, QuestionScope.Narrow(question, more.Documents), progress, cancel);
            var known = All().Select(source => source.Text).ToHashSet();
            var rows = more.Records.Where(row => !known.Contains(row.Text)).ToList();
            var chunks = ranked.Where(chunk => !known.Contains(chunk.Text)).Take(ChunksPerRound).ToList();
            records.AddRange(rows);
            documents.AddRange(chunks);
            return rows.Count + chunks.Count > 0;
        }
    }

    public static IReadOnlyList<Source> Number(IReadOnlyList<SearchResult> results) => [.. results.Select((result, index) => new Source(index + 1, result))];

    private async Task<IReadOnlyList<SearchResult>> RankAsync(
        string question, IReadOnlyList<SearchResult> found, IProgress<PipelineStep>? progress, CancellationToken cancel)
    {
        if (reranker is null || found.Count == 0)
            return found;

        var clock = Stopwatch.StartNew();
        var ranked = await Task.Run(() => reranker.Rerank(question, found, cancel), cancel);
        progress?.Report(new PipelineStep("Rerank", $"{ranked.Count} sources, the best one was number {PositionOf(ranked[0], found)}", clock.Elapsed));
        return ranked;
    }

    private static string Key(QueryPlan plan) => $"{plan.Question.Trim().TrimEnd('?', '.').ToLowerInvariant()}|{string.Join(',', plan.Sources.Order())}";

    private static int PositionOf(SearchResult chunk, IReadOnlyList<SearchResult> results) =>
        1 + results.Index().First(result => result.Item with { Score = chunk.Score } == chunk).Index;

    private static string Describe(BuiltContext context) =>
        $"{context.Chunks.Count} sources, {context.Tokens:N0} tokens"
        + (context.Shortened > 0 ? $"; {context.Shortened} shortened, {context.TokensBefore:N0} tokens before" : "");
}
