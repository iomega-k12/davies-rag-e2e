using System.Text.Json;
using Rag.Core;
using Rag.Core.Access;
using Rag.Core.Answering;
using Rag.Core.Caching;
using Rag.Core.Configuration;
using Rag.Core.Guardrails;
using Rag.Core.Routing;
using Rag.Core.Search;
using Rag.Core.StructuredData;

namespace Rag.Tests;

/// <summary>The customer database at work in the pipeline, together with the documents.</summary>
public class DatabaseAnswerTests
{
    private const string Database = DocumentSource.CustomerDatabase;

    private static readonly UserAccess Us = new("US business user", "business_user", "US");
    private static readonly UserAccess Executive = new("Executive", "executive", UserAccess.AllRegions);

    private static readonly FolderRules Rules = new(new Dictionary<string, FolderRule>
    {
        ["us"] = new("us_policies", "us_policy", "US", ["business_user", "executive"], "US policies", ["home", "travel"]),
        ["eu"] = new("eu_policies", "eu_policy", "EU", ["business_user", "executive"], "EU policies", ["home", "travel"]),
    });

    [Fact]
    public async Task Only_executives_see_the_database_in_the_plan()
    {
        Assert.DoesNotContain(SourceCatalog.For(Us, new("Q"), Rules, hasDatabase: true), source => source.IsDatabase);
        Assert.Contains(SourceCatalog.For(Executive, new("Q"), Rules, hasDatabase: true), source => source.IsDatabase);
        Assert.DoesNotContain(SourceCatalog.For(Executive, new("Q"), Rules), source => source.IsDatabase);
        Assert.DoesNotContain(SourceCatalog.For(Executive, new("Q", Product: "home"), Rules, hasDatabase: true), source => source.IsDatabase);

        // Even if the model names it, it isn't in the plan.
        var database = new FakeCustomerDatabase();
        await PrepareAsync(Us, [Database], database);
        Assert.Empty(database.Requests);
    }

    [Theory]
    [InlineData("")]
    [InlineData("made_up")]
    public async Task Customer_records_are_never_read_just_in_case(string chosen)
    {
        var database = new FakeCustomerDatabase();

        var prepared = await PrepareAsync(Executive, [chosen], database);

        Assert.Empty(database.Requests);
        Assert.Single(prepared.Sources);
    }

    [Fact]
    public async Task Rows_come_first_and_documents_follow()
    {
        var prepared = await PrepareAsync(Executive, [Database, "us_policy"], new FakeCustomerDatabase(FakeCustomerDatabase.Claims("CLM-1001")));

        Assert.Equal([true, false], prepared.Sources.Select(source => source.Chunk.IsFromDatabase));
        Assert.Contains("<source number=\"1\" document=\"Customer database\" section=\"claims with the status 'In review'\">", prepared.Prompt[1].Text);
        Assert.Contains("NOTE: [1] is the result of a query", prepared.Prompt[1].Text);
    }

    [Fact]
    public async Task Without_documents_in_the_plan_only_the_database_is_asked()
    {
        var prepared = await PrepareAsync(Executive, [Database], new FakeCustomerDatabase(FakeCustomerDatabase.Claims()));

        Assert.True(Assert.Single(prepared.Sources).Chunk.IsFromDatabase);
    }

    [Fact]
    public async Task If_the_database_holds_nothing_about_it_the_documents_are_searched()
    {
        var prepared = await PrepareAsync(Executive, [Database], new FakeCustomerDatabase(), StructuredDataSourceTests.Request("Impossible"));

        Assert.False(Assert.Single(prepared.Sources).Chunk.IsFromDatabase);
        Assert.DoesNotContain("NOTE: [1]", prepared.Prompt[1].Text);
    }

    [Fact]
    public async Task A_change_gets_a_clear_reply()
    {
        var prepared = await PrepareAsync(Executive, [Database], new FakeCustomerDatabase(), StructuredDataSourceTests.Request("Change"));

        Assert.Equal(Answer.ReadOnly, prepared.Finished);
    }

    [Fact]
    public async Task If_the_database_is_down_documents_still_answer_their_part()
    {
        var down = new RagException("down");

        Assert.Single((await PrepareAsync(Executive, [Database, "us_policy"], new FakeCustomerDatabase(down))).Sources);
        await Assert.ThrowsAsync<RagException>(() => PrepareAsync(Executive, [Database], new FakeCustomerDatabase(down)));
    }

    [Fact]
    public async Task An_answer_with_customer_records_is_not_stored()
    {
        var store = new FakeSemanticCache();
        var cache = new AnswerCache(store, new FakeEmbedder(), new SameQuestionChecker(new FakeChatClient()), new FakeDocumentVersion(), "models");

        async Task AskAsync(string source) => Assert.True((await new AnswerService(
            Pipeline([source], new FakeCustomerDatabase(FakeCustomerDatabase.Claims("CLM-1001")), cache: cache),
            new FakeChatClient(Draft("Yes [1]."))).AskAsync(Executive, new($"About {source}?"), cancel: Cancel)).Answered);

        await AskAsync(Database);
        Assert.Empty(store.Entries);
        await AskAsync("us_policy");
        Assert.Single(store.Entries);
    }

    [Theory]
    [InlineData(Database, "PersonalData", false)]
    [InlineData(Database, "Harmful", true)]
    [InlineData("us_policy", "PersonalData", true)]
    public async Task Customers_may_be_named_only_in_answers_from_the_database(string source, string verdict, bool isStopped)
    {
        var guard = new FakeChatClient($$"""{"kind":"{{verdict}}"}""");
        var pipeline = Pipeline([source], new FakeCustomerDatabase(FakeCustomerDatabase.Claims("CLM-1001")), output: new OutputGuard(guard));

        var answer = await new AnswerService(pipeline, new FakeChatClient(Draft("Asha Verma [1]."))).AskAsync(Executive, new("Who?"), cancel: Cancel);

        Assert.Equal(isStopped, answer.IsStopped);
    }

    [Fact]
    public async Task Card_numbers_are_stopped_even_in_answers_from_the_database()
    {
        var pipeline = Pipeline([Database], new FakeCustomerDatabase(FakeCustomerDatabase.Claims("CLM-1001")), output: new OutputGuard(new FakeChatClient()));

        var answer = await new AnswerService(pipeline, new FakeChatClient(Draft("The card is 4111 1111 1111 1111 [1]."))).AskAsync(Executive, new("Card?"), cancel: Cancel);

        Assert.True(answer.IsStopped);
    }

    private static CancellationToken Cancel => TestContext.Current.CancellationToken;

    private static string Draft(string answer) => JsonSerializer.Serialize(new { answered = true, answer });

    private static Task<PreparedAnswer> PrepareAsync(UserAccess user, string[] sources, FakeCustomerDatabase database, string? request = null) =>
        Pipeline(sources, database, request).PrepareAsync(user, new SearchRequest("Which claims are in review?"), cancel: Cancel);

    private static AnswerPipeline Pipeline(
        string[] sources, FakeCustomerDatabase database, string? request = null, AnswerCache? cache = null, OutputGuard? output = null) => new(
            new FakeDocumentSearch(FakeDocumentSearch.Chunk("Fire is covered.")),
            new QueryPlanner(new FakeChatClient(JsonSerializer.Serialize(new { question = "", searches = Array.Empty<string>(), sources, product = "" })), Rules, hasDatabase: true),
            outputGuard: output, cache: cache,
            database: new StructuredDataSource(database, new DatabaseRequestWriter(
                new FakeChatClient(request ?? StructuredDataSourceTests.Request("ClaimsWithStatus", "In review")))));
}
