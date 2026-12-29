using System.Text.Json;
using Microsoft.Extensions.AI;
using Rag.Core.Access;
using Rag.Core.Answering;
using Rag.Core.Caching;
using Rag.Core.Configuration;
using Rag.Core.Guardrails;
using Rag.Core.Routing;
using Rag.Core.Search;

namespace Rag.Tests;

/// <summary>The cache at work in the pipeline: who gets a stored answer, and what is stored at all.</summary>
public class CachedAnswerTests
{
    private const string Ok = """{"kind":"Ok"}""";
    private const string Same = """{"closest":1,"difference":"none","isSame":true}""";
    private const string NotSame = """{"closest":1,"difference":"another thing","isSame":false}""";

    private static readonly UserAccess User = new("US business user", "business_user", "US");
    private static readonly UserAccess Executive = new("Executive", "executive", UserAccess.AllRegions);

    private static readonly FolderRules Rules = new(new Dictionary<string, FolderRule>
    {
        ["us-policies"] = new("us_policies", "us_policy", "US", ["business_user", "executive"], "US policies", ["home", "travel"]),
    });

    private readonly FakeSemanticCache _redis = new();
    private readonly FakeDocumentVersion _documents = new();

    [Fact]
    public async Task The_same_question_is_answered_without_any_model()
    {
        var first = await AskAsync("Is fire covered?", Writer());
        var second = await AskAsync("  Is fire  covered? ", new FakeChatClient());

        Assert.Equal((false, true), (first.FromCache, second.FromCache));
        Assert.Equal((first.Text, first.Sources.Count), (second.Text, second.Sources.Count));
    }

    [Fact]
    public async Task A_question_in_other_words_is_answered_from_the_cache_if_the_model_agrees()
    {
        await AskAsync("Is fire covered?", Writer());

        Assert.True((await AskAsync("Do you pay after a fire?", new FakeChatClient(), new FakeChatClient(Same))).FromCache);
        Assert.False((await AskAsync("Is smoke covered?", Writer(), new FakeChatClient(NotSame))).FromCache);
    }

    [Fact]
    public async Task Another_figure_or_too_little_similarity_does_not_even_reach_the_model()
    {
        await AskAsync("What does HO-110 cover?", Writer());
        Assert.False((await AskAsync("What does HO-120 cover?", Writer())).FromCache);

        _redis.Entries.Clear();
        _redis.Similarity = 0.4;
        await AskAsync("Is fire covered?", Writer());
        Assert.False((await AskAsync("Who are you?", Writer())).FromCache);
    }

    [Fact]
    public async Task Another_access_group_or_filter_never_gets_the_answer()
    {
        await AskAsync("Is fire covered?", Writer(), user: Executive);

        Assert.False((await AskAsync("Is fire covered?", Writer())).FromCache);
        Assert.False((await AskAsync("Is fire covered?", Writer(), product: "home")).FromCache);
        Assert.True((await AskAsync("Is fire covered?", new FakeChatClient(), user: Executive)).FromCache);
    }

    [Fact]
    public async Task A_changed_document_makes_the_answer_unusable()
    {
        await AskAsync("Is fire covered?", Writer());
        _documents.Version = "2";

        Assert.False((await AskAsync("Is fire covered?", Writer())).FromCache);
    }

    [Fact]
    public async Task Declined_answers_and_private_questions_are_not_stored()
    {
        await AskAsync("Is fire covered?", new FakeChatClient("""{"answered":false,"answer":""}"""));
        Assert.Empty(_redis.Entries);

        await AskAsync("Is fire covered? My card is 4111 1111 1111 1111.", Writer());
        Assert.Empty(_redis.Entries);
    }

    [Fact]
    public async Task Without_Redis_the_question_is_answered_with_one_line_about_it()
    {
        _redis.IsDown = true;
        var steps = new Steps();

        var answer = await AskAsync("Is fire covered?", Writer(), progress: steps);

        Assert.Equal((true, false), (answer.Answered, answer.FromCache));
        Assert.Single(steps.All, step => step.Name == "Cache" && step.Detail.Contains("not available"));
    }

    [Fact]
    public async Task If_the_comparing_model_fails_the_question_is_answered_normally()
    {
        await AskAsync("Is fire covered?", Writer());

        Assert.False((await AskAsync("Is smoke covered?", Writer(), new FailingChatClient(new HttpRequestException()))).FromCache);
    }

    [Fact]
    public async Task The_same_text_skips_the_guard_model_but_other_words_do_not()
    {
        await AskAsync("Is fire covered?", Writer(), guard: new FakeChatClient(Ok));
        var unused = new FakeChatClient();
        var attack = new FakeChatClient("""{"kind":"Attack"}""");

        Assert.True((await AskAsync("Is fire covered?", new FakeChatClient(), guard: unused)).FromCache);
        Assert.Empty(unused.Requests);

        var stopped = await AskAsync("Is fire covered, my friend?", new FakeChatClient(), new FakeChatClient(Same), guard: attack);
        Assert.Equal((true, false), (stopped.IsStopped, stopped.FromCache));
    }

    [Fact]
    public async Task A_follow_up_is_looked_up_as_the_complete_question()
    {
        await AskAsync("Is fire covered in travel insurance?", Writer());

        var planner = new FakeChatClient(Plan(true, "Is fire covered in travel insurance?"));
        var answer = await AskAsync("What about travel?", new FakeChatClient(), planner: planner, chat: Chat);

        Assert.True(answer.FromCache);
    }

    [Theory]
    [InlineData("""not JSON""")]
    [InlineData("""{"needsChat":true,"question":"What about travel?","searches":[],"sources":[],"product":""}""")]
    public async Task A_follow_up_that_stays_unclear_is_neither_looked_up_nor_stored(string plan)
    {
        await AskAsync("What about travel?", Writer());

        var answer = await AskAsync("What about travel?", Writer(), planner: new FakeChatClient(plan), chat: Chat);

        Assert.False(answer.FromCache);
        Assert.Single(_redis.Entries);
    }

    private static ChatMessage[] Chat => [new(ChatRole.User, "Is fire covered?"), new(ChatRole.Assistant, "Yes.")];

    private static FakeChatClient Writer() => new("""{"answered":true,"answer":"Fire is covered [1]."}""");

    private static string Plan(bool needsChat, string question) =>
        JsonSerializer.Serialize(new { needsChat, question, searches = Array.Empty<string>(), sources = Array.Empty<string>(), product = "" });

    /// <param name="writer">Without replies, it fails as soon as anyone asks it to write.</param>
    /// <param name="comparer">The model that compares two questions.</param>
    private Task<Answer> AskAsync(
        string question, IChatClient writer, IChatClient? comparer = null, IChatClient? guard = null, IChatClient? planner = null,
        UserAccess? user = null, string? product = null, IProgress<PipelineStep>? progress = null, ChatMessage[]? chat = null)
    {
        var cache = new AnswerCache(_redis, new FakeEmbedder(), new SameQuestionChecker(comparer ?? new FakeChatClient()), _documents, "model");
        var pipeline = new AnswerPipeline(
            new FakeDocumentSearch(FakeDocumentSearch.Chunk("Fire is covered.")),
            planner is null ? null : new QueryPlanner(planner, Rules),
            inputGuard: guard is null ? null : new InputGuard(guard),
            cache: cache);
        return new AnswerService(pipeline, writer).AskAsync(
            user ?? User, new SearchRequest(question, Product: product), chat, progress, cancel: TestContext.Current.CancellationToken);
    }

    private sealed class Steps : IProgress<PipelineStep>
    {
        public List<PipelineStep> All { get; } = [];
        public void Report(PipelineStep step) => All.Add(step);
    }
}
