using System.Diagnostics;
using Microsoft.Extensions.AI;
using Rag.Core.Access;
using Rag.Core.Context;
using Rag.Core.Prompts;
using Rag.Core.Reranking;
using Rag.Core.Routing;
using Rag.Core.Search;

namespace Rag.Core.Answering;

/// <summary>Everything before and after the model writes. Later phases add their steps here.</summary>
/// <param name="planner">Without one, the question is searched as it is.</param>
/// <param name="reranker">Without one, the order of the search stays.</param>
/// <param name="compressor">Without one, whatever is over the token limit is left out.</param>
public sealed class AnswerPipeline(
    IDocumentSearch search, QueryPlanner? planner = null, IReranker? reranker = null, ContextCompressor? compressor = null)
{
    /// <summary>What search hands over. Reranking and the token limit decide how much of it is used.</summary>
    public const int Candidates = 20;

    private readonly PlannedSearch _search = new(search, planner);
    private readonly ContextBuilder _context = new(compressor);
    private readonly PromptTemplate _template = PromptTemplate.Load("answer");

    /// <summary>Finds the sources and fills the prompt. The number of results in the request isn't used.</summary>
    /// <param name="history">The chat before this question. Only the planner reads it: it makes the question complete.</param>
    public async Task<PreparedAnswer> PrepareAsync(
        UserAccess user, SearchRequest request, IReadOnlyList<ChatMessage>? history = null,
        IProgress<PipelineStep>? progress = null, CancellationToken cancel = default)
    {
        var (question, found) = await _search.RunAsync(user, request with { Limit = Candidates }, history ?? [], progress, cancel);
        var results = QuestionScope.Narrow(question, found);

        // Without sources, the model could only guess. So it isn't asked.
        if (results.Count == 0)
            return new PreparedAnswer([], [], Answer.Declined);

        IReadOnlyList<RankedChunk> ranking = [];
        if (reranker is not null)
        {
            var clock = Stopwatch.StartNew();
            var ranked = await Task.Run(() => reranker.Rerank(question, results, cancel), cancel);
            ranking = [.. ranked.Select(chunk => new RankedChunk(PositionOf(chunk, results), chunk))];
            progress?.Report(new PipelineStep("Rerank", $"{ranked.Count} sources, the best one was number {ranking[0].Before}", clock.Elapsed));
            results = ranked;
        }

        var fitting = Stopwatch.StartNew();
        var context = await _context.BuildAsync(question, results, isRanked: reranker is not null, cancel);
        progress?.Report(new PipelineStep("Fit", Describe(context), fitting.Elapsed));

        IReadOnlyList<Source> sources = [.. context.Chunks.Select((chunk, index) => new Source(index + 1, chunk))];
        var editions = PolicyEditions.Find(sources);
        var prompt = _template.Fill(new Dictionary<string, string>
        {
            ["sources"] = SourceFormatter.Format(sources),
            ["question"] = question,
            ["editions"] = editions?.Note ?? "",
        });
        return new PreparedAnswer(sources, prompt) { Editions = editions, Ranking = ranking };
    }

    private static int PositionOf(SearchResult chunk, IReadOnlyList<SearchResult> results) =>
        1 + results.Index().First(result => result.Item with { Score = chunk.Score } == chunk).Index;

    private static string Describe(BuiltContext context) =>
        $"{context.Chunks.Count} sources, {context.Tokens:N0} tokens"
        + (context.Shortened > 0 ? $"; {context.Shortened} shortened, {context.TokensBefore:N0} tokens before" : "");

    /// <summary>Decides whether a draft may be shown.</summary>
    /// <remarks>
    /// This proves that the cited sources exist, and that values for an old edition come from that edition.
    /// Whether the sources support every other claim is checked from phase 4.
    /// </remarks>
    public Task<CheckResult> CheckAsync(PreparedAnswer prepared, AnswerDraft draft, CancellationToken cancel = default)
    {
        cancel.ThrowIfCancellationRequested();
        return Task.FromResult(Check(prepared, draft));
    }

    private static CheckResult Check(PreparedAnswer prepared, AnswerDraft draft)
    {
        var editions = prepared.Editions;
        var old = editions is not null && editions.Supports(draft.OldEdition ?? "") ? draft.OldEdition!.Trim() : null;

        if (!draft.Answered || string.IsNullOrWhiteSpace(draft.Answer))
        {
            if (old is not null)
                return Accept(prepared, $"I found this only in the {editions!.Year} edition: {old}");
            return draft.Answered ? CheckResult.Reject("empty answer", "The answer is empty.") : CheckResult.Accept(Answer.Declined);
        }

        var cited = Citations.Find(draft.Answer);
        if (cited.Count == 0)
            return CheckResult.Reject("no source cited", "The answer cites no source. Add the number of a source after each claim.");

        var unknown = cited.Except(prepared.Sources.Select(source => source.Number)).Order().ToList();
        if (unknown.Count > 0)
            return CheckResult.Reject("unknown source", $"These sources don't exist: {string.Join(", ", unknown)}. Cite only the given sources.");

        // The old edition only matters if the answer is about that policy.
        var text = draft.Answer.Trim();
        return editions is null || !editions.Current.Any(source => cited.Contains(source.Number))
            ? Accept(prepared, text)
            : Accept(prepared, $"{text}\n\n{editions.Year} edition: {old ?? "I found no reliable answer for it. It can differ."}");
    }

    private static CheckResult Accept(PreparedAnswer prepared, string text)
    {
        var cited = Citations.Find(text);
        return CheckResult.Accept(new Answer(true, text, [.. prepared.Sources.Where(source => cited.Contains(source.Number))]));
    }
}
