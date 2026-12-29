using System.Diagnostics;
using Microsoft.Extensions.AI;
using Rag.Core.Access;
using Rag.Core.Guardrails;
using Rag.Core.Models;
using Rag.Core.Search;

namespace Rag.Core.Answering;

/// <summary>Answers one question: prepare, let the model write, check.</summary>
public sealed class AnswerService(AnswerPipeline pipeline, IAnswerWriter writer)
{
    private const int Attempts = 2;

    /// <summary>Shown if both drafts failed their checks.</summary>
    private const int ClosestSources = 3;

    /// <param name="model">Writes the answer itself, without tools.</param>
    public AnswerService(AnswerPipeline pipeline, IChatClient model) : this(pipeline, new ModelAnswerWriter(model)) { }

    /// <param name="history">The chat before this question, so that a follow-up can be understood.</param>
    /// <param name="onPrepared">Gets the sources and the prompt before the model is called, to show or measure them.</param>
    public async Task<Answer> AskAsync(
        UserAccess user, SearchRequest request, IReadOnlyList<ChatMessage>? history = null, IProgress<PipelineStep>? progress = null,
        Action<PreparedAnswer>? onPrepared = null, CancellationToken cancel = default)
    {
        var prepared = await pipeline.PrepareAsync(user, request, history, progress, cancel);
        onPrepared?.Invoke(prepared);
        if (prepared.Finished is { } finished)
            return finished;

        IReadOnlyList<ChatMessage> corrections = [];
        for (var attempt = 1; ; attempt++)
        {
            var clock = Stopwatch.StartNew();
            WrittenDraft written;
            try
            {
                written = await writer.WriteAsync(prepared, corrections, cancel);
            }
            catch (Exception ex) when (ContentFilter.Stopped(ex))
            {
                progress?.Report(new PipelineStep("Write", "stopped by Azure's content filter", clock.Elapsed));
                return Answer.For(GuardCategory.Attack);
            }
            progress?.Report(new PipelineStep(attempt == 1 ? "Write" : "Write again", "draft ready", clock.Elapsed));

            clock.Restart();
            // What a tool returned is a source like any other from here on: it has to be cited, and is checked.
            var complete = prepared with { Sources = [.. prepared.Sources, .. written.ToolSources] };
            var draft = written.Draft;
            var readable = draft is { Answer: not null };
            var result = readable
                ? await pipeline.CheckAsync(complete, draft!, cancel)
                : CheckResult.Reject("unreadable reply", "The reply isn't valid JSON with the fields that were asked for.");
            progress?.Report(new PipelineStep("Check", Describe(result), clock.Elapsed));

            if (result.Answer is { } answer)
                return answer;
            if (attempt == Attempts)
                return readable ? AnswerPipeline.WithNotes(prepared.Declined, prepared.Notes) with { Sources = Closest(complete, draft!) }
                    : throw new RagException("The model's reply couldn't be read, twice. Please ask again.");

            corrections = [new(ChatRole.Assistant, written.Text), new(ChatRole.User, $"{result.Problem} Write the answer again.")];
        }
    }

    /// <summary>What the rejected draft cited, then what fits the question best. The order in the prompt says little: both editions come first there.</summary>
    private static IReadOnlyList<Source> Closest(PreparedAnswer prepared, AnswerDraft draft)
    {
        var cited = Citations.Find(draft.Answer);
        return [.. prepared.Sources
            .OrderByDescending(source => cited.Contains(source.Number))
            .ThenByDescending(source => source.Chunk.Score)
            .Take(ClosestSources)];
    }

    private static string Describe(CheckResult result) => result.Answer switch
    {
        null => $"rejected: {result.Reason}",
        { Answered: true } answer => $"accepted, {answer.Sources.Count} cited{(result.Detail is null ? "" : $", {result.Detail}")}",
        { IsStopped: true } => result.Detail!,
        _ => "no answer in the sources",
    };
}
