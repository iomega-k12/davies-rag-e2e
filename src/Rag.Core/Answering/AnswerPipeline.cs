using System.Diagnostics;
using Microsoft.Extensions.AI;
using Rag.Core.Access;
using Rag.Core.Caching;
using Rag.Core.Context;
using Rag.Core.Federation;
using Rag.Core.Guardrails;
using Rag.Core.Prompts;
using Rag.Core.Reranking;
using Rag.Core.Routing;
using Rag.Core.Search;
using Rag.Core.StructuredData;
using Rag.Core.WebSearch;

namespace Rag.Core.Answering;

/// <summary>Everything before and after the model writes. Later phases add their steps here.</summary>
/// <param name="planner">Without one, the question is searched as it is.</param>
/// <param name="reranker">Without one, the order of the search stays.</param>
/// <param name="compressor">Without one, whatever is over the token limit is left out.</param>
/// <param name="inputGuard">Without one, every question is answered.</param>
/// <param name="grounding">Without one, only the source numbers and the old edition are checked.</param>
/// <param name="outputGuard">Without one, private or harmful text isn't found.</param>
/// <param name="cache">Without one, every answer is written anew.</param>
/// <param name="database">Without one, no customer records are read.</param>
/// <param name="web">Without one, nothing is searched online.</param>
/// <param name="sufficiency">Without one, there is a single search.</param>
public sealed class AnswerPipeline(
    IDocumentSearch search, QueryPlanner? planner = null, IReranker? reranker = null, ContextCompressor? compressor = null,
    InputGuard? inputGuard = null, GroundingChecker? grounding = null, OutputGuard? outputGuard = null,
    AnswerCache? cache = null, StructuredDataSource? database = null, WebSource? web = null, SufficiencyChecker? sufficiency = null)
{
    /// <summary>What search hands over. Reranking and the token limit decide how much of it is used.</summary>
    public const int Candidates = 20;

    private const string WebOnly = "This comes from websites, not from company documents.";

    private readonly ResearchLoop _research = new(new PlannedSearch(search, planner, database, web), new ContextBuilder(compressor), reranker, sufficiency);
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
        // Whoever asks for an online search wants a new one, not a stored answer.
        var isOnline = web is not null && WebSearchRequest.IsAsked(request.Question);
        var usesCache = cache is not null && !isOnline;
        CacheSlot? slot = null;
        if (usesCache && history.Count == 0)
        {
            var same = await LookUpAsync(() => cache!.FindSameAsync(user, request, request.Question, cancel), progress, isLast: false);
            if (same.Answer is { } known)
                return new PreparedAnswer([], [], known);
            slot = same.Slot;
        }

        // The plan and the cache don't wait for the guard's model. If it says no, their results are thrown away.
        using var early = CancellationTokenSource.CreateLinkedTokenSource(cancel);
        var planning = _research.Search.PlanAsync(user, request, history, progress, early.Token);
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
        if (usesCache && history.Count > 0 && plan is { IsComplete: true, UsesTools: false })
        {
            var lookup = await LookUpAsync(() => cache!.FindSameAsync(user, request, plan.Question, cancel), progress, isLast: false);
            if (lookup is { Answer: null, Slot: { } next })
                lookup = await LookUpAsync(() => cache!.FindSimilarAsync(next, cancel), progress);
            if (lookup.Answer is { } known)
                return new PreparedAnswer([], [], known);
            slot = lookup.Slot;
        }

        // Weather, time and preferences aren't in any document, so there is nothing to search.
        var usesTools = plan is { UsesTools: true };
        var found = plan is { NeedsSearch: false }
            ? new ResearchResult(plan.Question, []) { UsedLiveData = true }
            : await _research.RunAsync(user, request, plan, progress, cancel);
        if (found.ChangeRefused)
            return new PreparedAnswer([], [], Answer.ReadOnly);

        // Whoever got an online search doesn't need to hear about it.
        var declined = web is { IsAvailable: true } && !isOnline ? Answer.DeclinedWithHint : Answer.Declined;

        // Without sources and tools, the model could only guess. So it isn't asked.
        if (found.Sources.Count == 0 && !usesTools)
            return new PreparedAnswer([], [], WithNotes(declined, found.Notes));

        var sources = ResearchLoop.Number(found.Sources);
        var editions = PolicyEditions.Find([.. sources.Where(source => source.Chunk is { IsFromDatabase: false, IsFromWeb: false })]);
        var prompt = _template.Fill(new Dictionary<string, string>
        {
            ["sources"] = sources.Count > 0 ? SourceFormatter.Format(sources) : "(none yet)",
            ["question"] = found.Question,
            ["editions"] = editions?.Note ?? "",
            ["notes"] = SourceNotes.For(sources, isIncomplete: found.Notes.Count > 0, usesTools),
            ["style"] = Describe(request.Style),
        });
        return new PreparedAnswer(sources, prompt)
        {
            Question = found.Question,
            Editions = editions,
            Ranking = found.Ranking,
            Declined = declined,
            Notes = found.Notes,
            Rounds = found.Rounds,
            UsesTools = usesTools,
            // Records, websites and the weather change at any time, and records are personal. An answer with a gap would hide the full one later.
            CacheSlot = usesTools || found.UsedLiveData || found.Notes.Count > 0 ? null : slot,
        };
    }

    private static string Describe(AnswerStyle style) => style switch
    {
        AnswerStyle.Brief => "1 or 2 short sentences, or a short list if there are several values",
        AnswerStyle.Detailed => "a full explanation in up to 10 sentences or a list, with the conditions, limits and exceptions that the sources name",
        _ => "1 to 5 short sentences, or a short list",
    };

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

    /// <summary>Decides whether a draft may be shown, and stores it if it may.</summary>
    public async Task<CheckResult> CheckAsync(PreparedAnswer prepared, AnswerDraft draft, CancellationToken cancel = default)
    {
        var result = await JudgeAsync(prepared, draft, cancel);
        if (result.Answer is { IsStopped: false } checkedAnswer)
            result = result with { Answer = WithNotes(FromWebOnly(checkedAnswer), prepared.Notes) };
        if (cache is not null && prepared.CacheSlot is { } slot && result.Answer is { Answered: true } answer)
            await cache.StoreAsync(slot, answer, cancel);
        return result;
    }

    /// <summary>A user must not take a website for the company's own word.</summary>
    private static Answer FromWebOnly(Answer answer) =>
        answer.Answered && answer.Sources.Count > 0 && answer.Sources.All(source => source.Chunk.IsFromWeb)
            ? answer with { Text = $"{WebOnly} {answer.Text}" } : answer;

    /// <summary>Code adds these after the checks, because no source can support them.</summary>
    internal static Answer WithNotes(Answer answer, IReadOnlyList<string> notes) =>
        notes.Count == 0 ? answer : answer with { Text = $"{answer.Text}\n\n{string.Join(' ', notes)}" };

    private async Task<CheckResult> JudgeAsync(PreparedAnswer prepared, AnswerDraft draft, CancellationToken cancel)
    {
        cancel.ThrowIfCancellationRequested();
        var result = CheckForm(prepared, draft);
        if (result.Answer is not { Answered: true } answer)
            return result;

        // Code wrote this sentence, and no source can support it.
        var text = prepared.Editions is { } editions ? answer.Text.Replace(editions.NotFound, "").Trim() : answer.Text;
        var claims = grounding?.CheckAsync(prepared.Question, text, prepared.Sources, cancel) ?? Task.FromResult(new GroundingResult(0, "", []));
        var output = outputGuard?.CheckAsync(prepared.Question, text, prepared.Prompt[0].Text, mayShowPersonalData: answer.Sources.Any(source => source.Chunk.IsFromDatabase || source.Chunk.IsFromTool), cancel) ?? Task.FromResult(new GuardResult(GuardCategory.Ok, "rule"));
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
            return draft.Answered ? CheckResult.Reject("empty answer", "The answer is empty.") : CheckResult.Accept(prepared.Declined);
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
