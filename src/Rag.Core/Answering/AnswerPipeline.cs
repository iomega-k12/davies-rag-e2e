using System.Diagnostics;
using Microsoft.Extensions.AI;
using Rag.Core.Access;
using Rag.Core.Caching;
using Rag.Core.Context;
using Rag.Core.Guardrails;
using Rag.Core.Prompts;
using Rag.Core.Reranking;
using Rag.Core.Routing;
using Rag.Core.Search;
using Rag.Core.StructuredData;

namespace Rag.Core.Answering;

/// <summary>Everything before and after the model writes. Later phases add their steps here.</summary>
/// <param name="planner">Without one, the question is searched as it is.</param>
/// <param name="reranker">Without one, the order of the search stays.</param>
/// <param name="compressor">Without one, whatever is over the token limit is left out.</param>
/// <param name="inputGuard">Without one, every question is answered.</param>
/// <param name="grounding">Without one, only the source numbers and the old edition are checked.</param>
/// <param name="outputGuard">Without one, private or harmful text isn't found.</param>
/// <param name="cache">Without one, every answer is written anew.</param>
/// <param name="database">Without one, only documents are searched.</param>
public sealed class AnswerPipeline(
    IDocumentSearch search, QueryPlanner? planner = null, IReranker? reranker = null, ContextCompressor? compressor = null,
    InputGuard? inputGuard = null, GroundingChecker? grounding = null, OutputGuard? outputGuard = null,
    AnswerCache? cache = null, StructuredDataSource? database = null)
{
    /// <summary>What search hands over. Reranking and the token limit decide how much of it is used.</summary>
    public const int Candidates = 20;

    /// <summary>For the prompt, beside the question.</summary>
    private const string DatabaseNote =
        "\nNOTE: [1] is the result of a query in the customer database, made for this question. \"Asked\" says which rows it selected. "
        + "Give every row and value that the question asks for, as a list if there are several, even if it gets long. "
        + "Leave out what wasn't asked, and values that are (none). Use plain words instead of column names. Give the numbers of customers, policies and claims. "
        + "Write amounts from [1] with £ and a comma for thousands, such as £1,250. Copy values, and never count or calculate yourself. "
        + "If another source gives a different value for the same question, give both, and say which one is from the customer database and which one from which report. "
        + "If [1] has 0 rows, that is an answer too: set \"answered\" to true, answer in the words of the question, such as \"No customer has ...\" or \"There is no claim ...\", and cite [1].\n";

    private readonly PlannedSearch _search = new(search, planner, database);
    private readonly ContextBuilder _context = new(compressor);
    private readonly PromptTemplate _template = PromptTemplate.Load("answer");

    /// <summary>Checks the question, finds the sources and fills the prompt. The number of results in the request isn't used.</summary>
    /// <param name="history">The chat before this question. Only the planner reads it: it makes the question complete.</param>
    public async Task<PreparedAnswer> PrepareAsync(
        UserAccess user, SearchRequest request, IReadOnlyList<ChatMessage>? history = null,
        IProgress<PipelineStep>? progress = null, CancellationToken cancel = default)
    {
        request = request with { Limit = Candidates };
        history ??= [];

        // Rules are free, so nothing else starts before them.
        if (inputGuard is not null && InputGuard.CheckRules(request.Question) is { } byRule)
        {
            progress?.Report(new PipelineStep("Guard", byRule.ToString(), TimeSpan.Zero));
            return new PreparedAnswer([], [], Answer.For(byRule.Category));
        }

        // A stored question already passed the guard, so exactly the same text needs no second look.
        // A follow-up has to wait for the plan: "What about travel?" can mean anything.
        CacheSlot? slot = null;
        if (cache is not null && history.Count == 0)
        {
            var same = await LookUpAsync(() => cache.FindSameAsync(user, request, request.Question, cancel), progress, isLast: false);
            if (same.Answer is { } known)
                return new PreparedAnswer([], [], known);
            slot = same.Slot;
        }

        // The plan and the cache don't wait for the guard's model. If it says no, their results are thrown away.
        using var early = CancellationTokenSource.CreateLinkedTokenSource(cancel);
        var planning = _search.PlanAsync(user, request, history, progress, early.Token);
        var similar = slot is null ? null : LookUpAsync(() => cache!.FindSimilarAsync(slot, early.Token), progress);
        var background = similar is null ? planning : Task.WhenAll(planning, similar);
        if (inputGuard is not null
            && await GuardAsync(inputGuard, request.Question, history, background, early, progress, cancel) is { IsAllowed: false } stopped)
            return new PreparedAnswer([], [], Answer.For(stopped.Category));

        if (similar is not null)
        {
            var lookup = await similar;
            if (lookup.Answer is { } known)
            {
                await StopAsync(early, planning);
                return new PreparedAnswer([], [], known);
            }
            slot = lookup.Slot;
        }

        var plan = await planning;
        if (cache is not null && history.Count > 0 && plan is { IsComplete: true })
        {
            var lookup = await LookUpAsync(() => cache.FindSameAsync(user, request, plan.Question, cancel), progress, isLast: false);
            if (lookup is { Answer: null, Slot: { } next })
                lookup = await LookUpAsync(() => cache.FindSimilarAsync(next, cancel), progress);
            if (lookup.Answer is { } known)
                return new PreparedAnswer([], [], known);
            slot = lookup.Slot;
        }

        var (question, found, records) = await _search.SearchAsync(user, request, plan, progress, cancel);
        if (records is { Outcome: DatabaseOutcome.ChangeRefused })
            return new PreparedAnswer([], [], Answer.ReadOnly);

        var results = QuestionScope.Narrow(question, found);
        var rows = records?.Rows;

        // Without sources, the model could only guess. So it isn't asked.
        if (results.Count == 0 && rows is null)
            return new PreparedAnswer([], [], Answer.Declined);

        IReadOnlyList<RankedChunk> ranking = [];
        if (reranker is not null && results.Count > 0)
        {
            var clock = Stopwatch.StartNew();
            var ranked = await Task.Run(() => reranker.Rerank(question, results, cancel), cancel);
            ranking = [.. ranked.Select(chunk => new RankedChunk(PositionOf(chunk, results), chunk))];
            progress?.Report(new PipelineStep("Rerank", $"{ranked.Count} sources, the best one was number {ranking[0].Before}", clock.Elapsed));
            results = ranked;
        }

        var fitting = Stopwatch.StartNew();
        var context = await _context.BuildAsync(question, results, isRanked: reranker is not null, cancel);
        if (results.Count > 0)
            progress?.Report(new PipelineStep("Fit", Describe(context), fitting.Elapsed));

        // Rows are right or wrong, not more or less relevant. So they aren't reranked, never shortened, and come first.
        IReadOnlyList<SearchResult> all = rows is null ? context.Chunks : [rows, .. context.Chunks];
        IReadOnlyList<Source> sources = [.. all.Select((chunk, index) => new Source(index + 1, chunk))];
        var editions = PolicyEditions.Find(sources);
        var prompt = _template.Fill(new Dictionary<string, string>
        {
            ["sources"] = SourceFormatter.Format(sources),
            ["question"] = question,
            ["editions"] = editions?.Note ?? "",
            ["database"] = rows is null ? "" : DatabaseNote,
        });
        return new PreparedAnswer(sources, prompt)
        {
            Question = question,
            Editions = editions,
            Ranking = ranking,
            // Records change at any time, and they are personal. Also not stored if the database should have been part of the answer.
            CacheSlot = plan is { UsesDatabase: true } ? null : slot,
        };
    }

    /// <param name="isLast">False if another lookup follows. Then only a match or a failure is worth a line.</param>
    private static async Task<CacheLookup> LookUpAsync(Func<Task<CacheLookup>> find, IProgress<PipelineStep>? progress, bool isLast = true)
    {
        var clock = Stopwatch.StartNew();
        var lookup = await find();
        if (isLast || lookup.Answer is not null || lookup.Slot is null)
            progress?.Report(new PipelineStep("Cache", lookup.Detail, clock.Elapsed));
        return lookup;
    }

    /// <summary>Stops work whose result isn't needed, and waits until it has ended.</summary>
    private static async Task StopAsync(CancellationTokenSource early, Task work)
    {
        await early.CancelAsync();
        await work.ConfigureAwait(ConfigureAwaitOptions.SuppressThrowing);
    }

    private static async Task<GuardResult> GuardAsync(
        InputGuard guard, string question, IReadOnlyList<ChatMessage> history,
        Task background, CancellationTokenSource early, IProgress<PipelineStep>? progress, CancellationToken cancel)
    {
        var clock = Stopwatch.StartNew();
        GuardResult? result = null;
        try
        {
            result = await guard.CheckModelAsync(question, history, cancel);
            progress?.Report(new PipelineStep("Guard", result.ToString(), clock.Elapsed));
            return result;
        }
        finally
        {
            if (result is not { IsAllowed: true })
                await StopAsync(early, background);
        }
    }

    private static int PositionOf(SearchResult chunk, IReadOnlyList<SearchResult> results) =>
        1 + results.Index().First(result => result.Item with { Score = chunk.Score } == chunk).Index;

    private static string Describe(BuiltContext context) =>
        $"{context.Chunks.Count} sources, {context.Tokens:N0} tokens"
        + (context.Shortened > 0 ? $"; {context.Shortened} shortened, {context.TokensBefore:N0} tokens before" : "");

    /// <summary>Decides whether a draft may be shown, and stores it if it may.</summary>
    public async Task<CheckResult> CheckAsync(PreparedAnswer prepared, AnswerDraft draft, CancellationToken cancel = default)
    {
        var result = await JudgeAsync(prepared, draft, cancel);
        if (cache is not null && prepared.CacheSlot is { } slot && result.Answer is { Answered: true } answer)
            await cache.StoreAsync(slot, answer, cancel);
        return result;
    }

    private async Task<CheckResult> JudgeAsync(PreparedAnswer prepared, AnswerDraft draft, CancellationToken cancel)
    {
        cancel.ThrowIfCancellationRequested();
        var result = CheckForm(prepared, draft);
        if (result.Answer is not { Answered: true } answer)
            return result;

        // Code wrote this sentence, and no source can support it.
        var text = prepared.Editions is { } editions ? answer.Text.Replace(editions.NotFound, "").Trim() : answer.Text;
        var claims = grounding?.CheckAsync(prepared.Question, text, prepared.Sources, cancel) ?? Task.FromResult(new GroundingResult(0, "", []));
        var output = outputGuard?.CheckAsync(prepared.Question, text, prepared.Prompt[0].Text, showsCustomerRecords: answer.Sources.Any(source => source.Chunk.IsFromDatabase), cancel) ?? Task.FromResult(new GuardResult(GuardCategory.Ok, "rule"));
        await Task.WhenAll(claims, output);

        if (!output.Result.IsAllowed)
            return CheckResult.Accept(Answer.For(output.Result.Category)) with { Detail = output.Result.ToString() };
        if (!claims.Result.IsGrounded)
            return CheckResult.Reject(claims.Result.Reason, string.Join('\n', claims.Result.Problems));
        return result with { Detail = grounding is null ? null : $"{claims.Result.Claims} claims supported" };
    }

    /// <summary>What code can decide alone: the cited sources exist, and values for an old edition come from that edition.</summary>
    private static CheckResult CheckForm(PreparedAnswer prepared, AnswerDraft draft)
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
            : Accept(prepared, $"{text}\n\n{(old is null ? editions.NotFound : $"{editions.Year} edition: {old}")}");
    }

    private static CheckResult Accept(PreparedAnswer prepared, string text)
    {
        var cited = Citations.Find(text);
        return CheckResult.Accept(new Answer(true, text, [.. prepared.Sources.Where(source => cited.Contains(source.Number))]));
    }
}
