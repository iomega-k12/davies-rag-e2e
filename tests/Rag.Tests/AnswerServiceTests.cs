using System.Text.Json;
using Microsoft.Extensions.AI;
using Rag.Core;
using Rag.Core.Access;
using Rag.Core.Answering;
using Rag.Core.Search;

namespace Rag.Tests;

public class AnswerServiceTests
{
    private static readonly UserAccess User = new("US business user", "business_user", "US");
    private static readonly SearchRequest Question = new("Is flood covered?");
    private static readonly SearchResult[] TwoChunks = [FakeDocumentSearch.Chunk("Floods are excluded."), FakeDocumentSearch.Chunk("Fire is covered.")];

    [Fact]
    public async Task Only_cited_sources_are_listed_with_their_own_number()
    {
        var answer = await Service(new FakeChatClient(Reply("Fire is covered [2].")), TwoChunks).AskAsync(User, Question, cancel: Cancel);

        Assert.True(answer.Answered);
        Assert.Equal("Fire is covered [2].", answer.Text);
        Assert.Equal((2, "Fire is covered."), (Assert.Single(answer.Sources).Number, answer.Sources[0].Chunk.Text));
    }

    [Fact]
    public async Task Without_results_the_model_is_not_called()
    {
        var model = new FakeChatClient();

        Assert.Equal(Answer.Declined, await Service(model).AskAsync(User, Question, cancel: Cancel));
        Assert.Empty(model.Requests);
    }

    [Fact]
    public async Task The_model_can_say_that_the_sources_do_not_answer()
    {
        var model = new FakeChatClient(Reply("", answered: false));

        Assert.Equal(Answer.Declined, await Service(model, TwoChunks).AskAsync(User, Question, cancel: Cancel));
        Assert.Single(model.Requests);
    }

    [Theory]
    [InlineData("Fire is covered [7].", "7")]      // invented
    [InlineData("Fire is covered [2][3].", "3")]   // one of them invented
    [InlineData("Fire is covered.", "cites no source")]
    [InlineData(" ", "empty")]
    public async Task A_bad_draft_is_written_again_and_the_model_learns_why(string draft, string reason)
    {
        var model = new FakeChatClient(Reply(draft), Reply("Fire is covered [2]."));

        var answer = await Service(model, TwoChunks).AskAsync(User, Question, cancel: Cancel);

        Assert.True(answer.Answered);
        Assert.Contains(reason, model.Requests[1][^1].Text);
    }

    [Fact]
    public async Task Two_bad_drafts_are_declined_without_a_third_attempt()
    {
        var model = new FakeChatClient(Reply("Yes [7]."), Reply("Yes [8]."));

        var answer = await Service(model, TwoChunks).AskAsync(User, Question, cancel: Cancel);

        Assert.Equal((false, Answer.NotFound), (answer.Answered, answer.Text));
        Assert.Equal(2, answer.Sources.Count);   // the closest ones, to read
        Assert.Equal(2, model.Requests.Count);
    }

    [Fact]
    public async Task The_closest_sources_are_the_cited_ones_and_then_the_best()
    {
        SearchResult[] chunks = [.. new[] { 1f, 9f, 2f, 5f }.Select(score => FakeDocumentSearch.Chunk($"Text {score}") with { Score = score })];

        var answer = await Service(new FakeChatClient(Reply("Yes [7]."), Reply("Yes [1][8].")), chunks).AskAsync(User, Question, cancel: Cancel);

        Assert.Equal([1, 2, 4], answer.Sources.Select(source => source.Number));
    }

    [Theory]
    [InlineData("not JSON")]
    [InlineData("{}")]
    public async Task An_unreadable_reply_gets_one_more_attempt(string bad)
    {
        var answer = await Service(new FakeChatClient(bad, Reply("Fire is covered [2].")), TwoChunks).AskAsync(User, Question, cancel: Cancel);
        Assert.True(answer.Answered);

        await Assert.ThrowsAsync<RagException>(() => Service(new FakeChatClient(bad, bad), TwoChunks).AskAsync(User, Question, cancel: Cancel));
    }

    [Fact]
    public async Task Steps_are_reported_without_any_document_text()
    {
        var steps = new StepList();

        await Service(new FakeChatClient(Reply("Yes [7]."), Reply("Fire is covered [2].")), TwoChunks).AskAsync(User, Question, progress: steps, cancel: Cancel);

        Assert.Equal(["Search", "Fit", "Write", "Check", "Write again", "Check"], steps.Select(step => step.Name));
        Assert.Equal("rejected: unknown source", steps[3].Detail);
        Assert.DoesNotContain(steps, step => step.Detail.Contains("Fire"));
    }

    [Fact]
    public async Task Cancelling_stops_before_the_model_is_called()
    {
        var model = new FakeChatClient(Reply("Yes [1]."));
        using var stop = new CancellationTokenSource();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() =>
            Service(model, TwoChunks).AskAsync(User, Question, onPrepared: _ => stop.Cancel(), cancel: stop.Token));
        Assert.Empty(model.Requests);
    }

    private static CancellationToken Cancel => TestContext.Current.CancellationToken;

    private static AnswerService Service(IChatClient model, params SearchResult[] chunks) =>
        new(new AnswerPipeline(new FakeDocumentSearch(chunks)), model);

    private static string Reply(string text, bool answered = true) => JsonSerializer.Serialize(new { answered, answer = text });

    private sealed class StepList : List<PipelineStep>, IProgress<PipelineStep>
    {
        public void Report(PipelineStep step) => Add(step);
    }
}
