using System.Text.Json;
using Rag.Core;
using Rag.Core.Access;
using Rag.Core.StructuredData;

namespace Rag.Tests;

public class StructuredDataSourceTests
{
    private const string Sql = "SELECT COUNT(*) AS Claims FROM Claims";

    private static readonly UserAccess Executive = new("Executive", "executive", UserAccess.AllRegions);

    [Theory]
    [InlineData("business_user", "US")]
    [InlineData("business_user", "EU")]
    [InlineData("business_user", "All")]
    [InlineData("", "All")]
    public async Task Nobody_else_reaches_the_model_or_the_database(string role, string region)
    {
        var (model, database) = (new FakeChatClient(), new FakeCustomerDatabase());

        var found = await FindAsync(model, database, new UserAccess("Somebody", role, region));

        Assert.Equal((DatabaseOutcome.NoAccess, null), (found.Outcome, found.Rows));
        Assert.Empty(model.Requests);
        Assert.Empty(database.Requests);
    }

    [Fact]
    public async Task A_function_becomes_a_source_without_SQL()
    {
        var database = new FakeCustomerDatabase(FakeCustomerDatabase.Claims("CLM-1001", "CLM-1010"));

        var found = await FindAsync(new FakeChatClient(Request("ClaimsWithStatus", "In review")), database);

        Assert.Equal(["ClaimsWithStatus In review"], database.Requests);
        Assert.Equal((DatabaseOutcome.Found, null, true), (found.Outcome, found.Rows!.Sql, found.Rows.IsFromDatabase));
        Assert.Contains("CLM-1010", found.Rows.Text);
        Assert.Contains("2 rows", found.Detail);
        Assert.DoesNotContain("CLM-1010", found.Detail);
    }

    [Fact]
    public async Task Generated_SQL_is_shown_with_the_source()
    {
        var database = new FakeCustomerDatabase(FakeCustomerDatabase.Claims("20"));

        var found = await FindAsync(new FakeChatClient(Request("Query", sql: Sql)), database);

        Assert.Equal([Sql], database.Requests);
        Assert.Equal(Sql, found.Rows!.Sql);
    }

    [Fact]
    public async Task No_rows_are_a_source_too()
    {
        var found = await FindAsync(new FakeChatClient(Request("ShowClaim", "CLM-9999")), new FakeCustomerDatabase(FakeCustomerDatabase.Claims()));

        Assert.Equal(DatabaseOutcome.Found, found.Outcome);
        Assert.Contains("0 rows", found.Rows!.Text);
    }

    [Fact]
    public async Task Refused_SQL_never_runs_and_may_be_corrected_once()
    {
        var model = new FakeChatClient(Request("Query", sql: "SELECT name FROM sys.tables"), Request("Query", sql: Sql));
        var database = new FakeCustomerDatabase(FakeCustomerDatabase.Claims("20"));

        var found = await FindAsync(model, database);

        Assert.Equal(DatabaseOutcome.Found, found.Outcome);
        Assert.Equal([Sql], database.Requests);
        Assert.Contains("The table 'tables' isn't allowed", model.Requests[1][^1].Text);
    }

    [Fact]
    public async Task After_two_failures_there_is_no_answer()
    {
        var wrong = new DatabaseQueryException("Invalid column name 'X'.");
        var database = new FakeCustomerDatabase(wrong, wrong);

        var found = await FindAsync(new FakeChatClient(Request("Query", sql: Sql), Request("Query", sql: Sql)), database);

        Assert.Equal((DatabaseOutcome.NoAnswer, null), (found.Outcome, found.Rows));
        Assert.Equal(2, database.Requests.Count);
    }

    [Fact]
    public async Task SQL_without_a_result_is_written_again_once()
    {
        const string Wider = "SELECT ClaimNumber, Status FROM Claims";
        var model = new FakeChatClient(Request("Query", sql: Sql), Request("Query", sql: Wider));

        var found = await FindAsync(model, new FakeCustomerDatabase(FakeCustomerDatabase.Claims(), FakeCustomerDatabase.Claims("CLM-1007")));

        Assert.Equal(Wider, found.Rows!.Sql);
        Assert.Contains("0 rows", model.Requests[1][^1].Text);
    }

    [Theory]
    [InlineData("Query")]
    [InlineData("Impossible")]
    public async Task If_the_second_try_is_no_better_nothing_found_is_the_result(string second)
    {
        var model = new FakeChatClient(Request("Query", sql: Sql), Request(second, sql: Sql));

        var found = await FindAsync(model, new FakeCustomerDatabase(FakeCustomerDatabase.Claims(), new DatabaseQueryException("wrong")));

        Assert.Equal((DatabaseOutcome.Found, Sql), (found.Outcome, found.Rows?.Sql));
    }

    [Theory]
    [InlineData("Change", DatabaseOutcome.ChangeRefused)]
    [InlineData("Impossible", DatabaseOutcome.NoAnswer)]
    public async Task Some_questions_never_reach_the_database(string action, DatabaseOutcome outcome)
    {
        var database = new FakeCustomerDatabase();

        Assert.Equal(outcome, (await FindAsync(new FakeChatClient(Request(action, sql: "DELETE FROM Claims")), database)).Outcome);
        Assert.Empty(database.Requests);
    }

    [Fact]
    public async Task A_database_that_is_down_is_not_a_missing_record() =>
        await Assert.ThrowsAsync<RagException>(() => FindAsync(new FakeChatClient(Request("ShowClaim", "CLM-1")), new FakeCustomerDatabase(new RagException("down"))));

    internal static string Request(string action, string value = "", string sql = "") => JsonSerializer.Serialize(new { action, value, sql });

    private static Task<DatabaseLookup> FindAsync(FakeChatClient model, FakeCustomerDatabase database, UserAccess? user = null) =>
        new StructuredDataSource(database, new DatabaseRequestWriter(model)).FindAsync(user ?? Executive, "Question?", TestContext.Current.CancellationToken);
}
