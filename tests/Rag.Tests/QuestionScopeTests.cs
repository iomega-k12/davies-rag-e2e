using Rag.Core.Answering;
using Rag.Core.Search;

namespace Rag.Tests;

public class QuestionScopeTests
{
    private static readonly SearchResult[] Chunks =
    [
        FakeDocumentSearch.Chunk("Current", "Home Policy"),
        FakeDocumentSearch.Chunk("Old", "Home Policy (2009 edition)"),
        FakeDocumentSearch.Chunk("European", "Home Policy for Europe", "eu-policies/eu-home.pdf", "EU"),
        FakeDocumentSearch.Chunk("Prices", "Annual report", "financial/annual-report.pdf", "Global"),
    ];

    [Theory]
    [InlineData("What does the US home policy say about hail?", "1,2,4")]
    [InlineData("Is hail covered by EU insurance?", "3,4")]
    [InlineData("How much will US car insurance prices go up?", "1,2,4")]
    [InlineData("Compare the US policy with the EU policy", "1,2,3,4")]
    [InlineData("Compare theft in the US and the EU home policy", "1,2,3,4")]
    [InlineData("Does my policy cover a trip to the US?", "1,2,3,4")]           // a place
    [InlineData("Can you tell us which policy applies?", "1,2,3,4")]            // a pronoun
    [InlineData("What was the dwelling limit in the 2009 edition?", "2,3,4")]
    [InlineData("What did the 2009 US home policy pay?", "2,4")]
    [InlineData("What did the policy from 2009 pay?", "2,3,4")]
    [InlineData("My roof was built in 2009. Is it covered?", "1,2,3,4")]        // a date
    public void Only_sources_about_what_the_question_names_are_kept(string question, string expected) =>
        Assert.Equal(expected, string.Join(',', QuestionScope.Narrow(question, Chunks).Select(chunk => Array.IndexOf(Chunks, chunk) + 1)));

    [Fact]
    public async Task If_nothing_is_left_the_model_is_not_called()
    {
        var model = new FakeChatClient();
        var search = new FakeDocumentSearch(Chunks[2]);
        var answer = await new AnswerService(new AnswerPipeline(search), model).AskAsync(
            new("EU business user", "business_user", "EU"), new("What does the US home policy say?"), cancel: TestContext.Current.CancellationToken);

        Assert.False(answer.Answered);
        Assert.Empty(model.Requests);
    }
}
