using System.Text.Json;
using Rag.Core.Access;
using Rag.Core.Answering;
using Rag.Core.Search;

namespace Rag.Tests;

public class PolicyEditionsTests
{
    private const string NotFound = "\n\n2009 edition: I found no reliable answer for it. It can differ.";

    private static readonly SearchResult[] Chunks =
    [
        FakeDocumentSearch.Chunk("Theft of jewelry: $1,500. Report within 30 days.", "Home Policy"),
        FakeDocumentSearch.Chunk("Theft of jewelry: $1,000. Report within 60 days.", "Home Policy (2009 edition)"),
        FakeDocumentSearch.Chunk("Repairs start within 180 days.", "Home Policy (2009 edition)"),
        FakeDocumentSearch.Chunk("Baggage: $500.", "Travel Policy"),
    ];

    [Theory]
    [InlineData("$1,000 [2].", "\n\n2009 edition: $1,000 [2].")]
    [InlineData("The 2009 limit is $1,000 [2][3].", "\n\n2009 edition: The 2009 limit is $1,000 [2][3].")]
    [InlineData("", NotFound)]
    [InlineData("It is also $1,500 [3].", NotFound)]          // the current value
    [InlineData("It is also $1,500 [1].", NotFound)]          // the current source
    [InlineData("$1,000.", NotFound)]                         // no source
    [InlineData("30 days [2]", NotFound)]
    public async Task Only_values_of_the_old_edition_are_shown_for_it(string old, string expected)
    {
        var (answer, model) = await AskAsync("Ring stolen?", "Up to $1,500 [1].", old);

        Assert.Equal("Up to $1,500 [1]." + expected, answer.Text);
        Assert.Single(model.Requests);
        Assert.Contains("[1] belong to the current Home Policy, but [2][3] to its 2009 edition", model.Requests[0][1].Text);
    }

    [Fact]
    public async Task An_answer_about_another_policy_does_not_mention_editions() =>
        Assert.Equal("Up to $500 [4].", (await AskAsync("Bag stolen?", "Up to $500 [4].", "$1,000 [2]")).Answer.Text);

    [Fact]
    public async Task An_answer_found_only_in_the_old_edition_says_so()
    {
        var (answer, _) = await AskAsync("When do repairs start?", "", "Within 180 days [3].", answered: false);

        Assert.True(answer.Answered);
        Assert.Equal("I found this only in the 2009 edition: Within 180 days [3].", answer.Text);
    }

    [Fact]
    public async Task If_the_question_names_the_old_edition_the_current_policy_is_left_out()
    {
        var (answer, model) = await AskAsync("Ring limit in the 2009 edition?", "$1,000 [2].", "");

        Assert.Equal("$1,000 [2].", answer.Text);
        Assert.DoesNotContain("$1,500", model.Requests[0][1].Text);
        Assert.DoesNotContain("NOTE", model.Requests[0][1].Text);
    }

    private static async Task<(Answer Answer, FakeChatClient Model)> AskAsync(string question, string text, string old, bool answered = true)
    {
        var model = new FakeChatClient(JsonSerializer.Serialize(new { answered, answer = text, oldEdition = old }));
        var service = new AnswerService(new AnswerPipeline(new FakeDocumentSearch(Chunks)), model);
        var answer = await service.AskAsync(
            new UserAccess("US business user", "business_user", "US"), new SearchRequest(question), cancel: TestContext.Current.CancellationToken);
        return (answer, model);
    }
}
