using System.Diagnostics;
using Microsoft.Extensions.AI;
using Rag.Core.Access;
using Rag.Core.Search;

namespace Rag.Core.Answering;

/// <summary>Answers one question: prepare, let the model write, check.</summary>
public sealed class AnswerService(AnswerPipeline pipeline, IChatClient model)
{
    private const int Attempts = 2;

    /// <summary>A little thinking before writing. Without it, the model often applied an EU value to a question about the US.</summary>
    private static readonly ChatOptions Options = new() { Reasoning = new ReasoningOptions { Effort = ReasoningEffort.Low } };

    /// <param name="onPrepared">Gets the sources and the prompt before the model is called, to show or measure them.</param>
    public async Task<Answer> AskAsync(
        UserAccess user, SearchRequest request, IProgress<PipelineStep>? progress = null,
        Action<PreparedAnswer>? onPrepared = null, CancellationToken cancel = default)
    {
        var prepared = await pipeline.PrepareAsync(user, request, progress, cancel);
        onPrepared?.Invoke(prepared);
        if (prepared.Finished is { } finished)
            return finished;

        var messages = prepared.Prompt.ToList();
        for (var attempt = 1; ; attempt++)
        {
            var clock = Stopwatch.StartNew();
            var response = await model.GetResponseAsync<AnswerDraft>(messages, Options, cancellationToken: cancel);
            var readable = response.TryGetResult(out var draft) && draft is { Answer: not null };
            var result = readable
                ? await pipeline.CheckAsync(prepared, draft!, cancel)
                : CheckResult.Reject("unreadable reply", "The reply isn't valid JSON with the fields that were asked for.");
            progress?.Report(new PipelineStep(attempt == 1 ? "Write" : "Write again", Describe(result), clock.Elapsed));

            if (result.Answer is { } answer)
                return answer;
            if (attempt == Attempts)
                return readable ? Answer.Declined : throw new RagException("The model's reply couldn't be read, twice. Please ask again.");

            messages.AddRange([new(ChatRole.Assistant, response.Text), new(ChatRole.User, $"{result.Problem} Write the answer again.")]);
        }
    }

    private static string Describe(CheckResult result) => result.Answer switch
    {
        null => $"rejected: {result.Reason}",
        { Answered: true } answer => $"accepted, {answer.Sources.Count} cited",
        _ => "no answer in the sources",
    };
}
