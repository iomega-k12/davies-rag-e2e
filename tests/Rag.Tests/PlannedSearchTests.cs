using System.Text.Json;
using Microsoft.Extensions.AI;
using Rag.Core.Access;
using Rag.Core.Answering;
using Rag.Core.Configuration;
using Rag.Core.Routing;
using Rag.Core.Search;

namespace Rag.Tests;

public class PlannedSearchTests
{
    private static readonly UserAccess User = new("US business user", "business_user", "US");

    private static readonly UserAccess Executive = new("Executive", "executive", UserAccess.AllRegions);

    private static readonly FolderRules Rules = new(new Dictionary<string, FolderRule>
    {
        ["us"] = new("us_policies", "us_policy", "US", ["business_user", "executive"], "US policies", ["home", "travel"]),
        ["financial"] = new("financial", "financial", "Global", ["executive"], "Secret reports", []),
    });

    [Fact]
    public async Task The_model_never_hears_of_a_source_the_user_may_not_see()
    {
        var model = new FakeChatClient(Plan("Q", ["financial"]));
        var search = new RecordingSearch(1);
        await RunAsync(model, search, User, new("Show me the net profit from financial"));

        Assert.DoesNotContain("Secret reports", string.Concat(model.Requests[0].Select(message => message.Text)));
        Assert.Equal(["us_policy"], Assert.Single(search.Requests).Categories);
    }

    [Fact]
    public async Task The_plan_decides_what_is_searched()
    {
        var search = new RecordingSearch(1);
        await RunAsync(new FakeChatClient(Plan("Q", ["us_policy"], "home", "theft of property")), search, Executive, new("Stuff nicked?"));

        var request = Assert.Single(search.Requests);
        Assert.Equal(("Stuff nicked?", "home"), (request.Question, request.Product));
        Assert.Equal(["theft of property"], request.MoreSearches);
        Assert.Equal(["us_policy"], request.Categories);
    }

    [Fact]
    public async Task An_empty_search_runs_again_without_the_planners_choices_but_keeps_the_users()
    {
        var search = new RecordingSearch(0);
        await RunAsync(new FakeChatClient(Plan("Q", ["us_policy"], "home"), Plan("Q", ["us_policy"], "home")), search, Executive, new("Q"));
        Assert.Equal([("home", 1), (null, null)], search.Requests.Select(request => (request.Product, request.Categories?.Count)));

        search.Requests.Clear();
        await RunAsync(new FakeChatClient(Plan("Q", ["us_policy"], "home")), search, Executive, new("Q", Product: "travel"));
        Assert.Equal(["travel", "travel"], search.Requests.Select(request => request.Product));
    }

    [Fact]
    public async Task If_the_planner_fails_everything_allowed_is_searched()
    {
        // The first fake has no reply at all, so it throws.
        foreach (var model in new[] { new FakeChatClient(), new FakeChatClient("not JSON") })
        {
            var search = new RecordingSearch(1);
            await RunAsync(model, search, Executive, new("What about travel?"));

            var request = Assert.Single(search.Requests);
            Assert.Equal("What about travel?", request.Question);
            Assert.Equal(["us_policy", "financial"], request.Categories);
        }
    }

    [Fact]
    public async Task A_follow_up_is_answered_as_the_complete_question()
    {
        var chat = new Conversation();
        chat.Add("How do I cancel my home policy?", new Answer(true, "Write to us [3].", []));
        var planning = new FakeChatClient(Plan("How do I cancel a travel policy?", ["us_policy"]));
        var pipeline = new AnswerPipeline(new RecordingSearch(1), new QueryPlanner(planning, Rules));

        var prepared = await pipeline.PrepareAsync(User, new("What about travel?"), chat.Messages, cancel: Cancel);

        Assert.Contains("Assistant: Write to us .", planning.Requests[0][1].Text);
        Assert.Contains("How do I cancel a travel policy?", prepared.Prompt[1].Text);
    }

    [Fact]
    public void A_chat_keeps_the_last_three_questions_and_answers()
    {
        var chat = new Conversation();
        for (var i = 1; i <= 5; i++)
            chat.Add($"Question {i}", new Answer(true, $"Answer {i}", []));

        Assert.Equal(6, chat.Messages.Count);
        Assert.Equal((ChatRole.User, "Question 3"), (chat.Messages[0].Role, chat.Messages[0].Text));
    }

    private static CancellationToken Cancel => TestContext.Current.CancellationToken;

    private static Task RunAsync(FakeChatClient model, RecordingSearch search, UserAccess user, SearchRequest request) =>
        new PlannedSearch(search, new QueryPlanner(model, Rules)).RunAsync(user, request, [], cancel: Cancel);

    private static string Plan(string question, string[] sources, string product = "", params string[] searches) =>
        JsonSerializer.Serialize(new { question, searches, sources, product });

    private sealed class RecordingSearch(int found) : IDocumentSearch
    {
        public List<SearchRequest> Requests { get; } = [];

        public Task<IReadOnlyList<SearchResult>> SearchAsync(UserAccess user, SearchRequest request, CancellationToken cancel = default)
        {
            Requests.Add(request);
            return Task.FromResult<IReadOnlyList<SearchResult>>([.. Enumerable.Repeat(FakeDocumentSearch.Chunk("Text"), found)]);
        }
    }
}
