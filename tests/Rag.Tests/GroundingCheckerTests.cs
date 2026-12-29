using Rag.Core;
using Rag.Core.Answering;
using Rag.Core.Guardrails;

namespace Rag.Tests;

public class GroundingCheckerTests
{
    private const string Supported = """{"claims":[{"text":"Up to $1,500","evidence":"Jewelry up to $1,500","source":1,"isSupported":true}]}""";

    [Theory]
    [InlineData("Up to $15,000 [1].", "15000")]
    [InlineData("Up to 8% [1].", "8")]                     // only "82.8%" is in the source
    [InlineData("HO-130 covers it [1].", "HO-130")]
    public async Task An_unknown_figure_is_rejected_without_a_model_call(string answer, string figure)
    {
        var model = new FakeChatClient();

        var result = await CheckAsync(model, answer);

        Assert.False(result.IsGrounded);
        Assert.Contains(figure, Assert.Single(result.Problems));
        Assert.Empty(model.Requests);
    }

    [Theory]
    [InlineData("Up to $1,500 [1].")]
    [InlineData("Up to $1500 with HO\u2011120 [1].")]                  // another way to write the same
    [InlineData("1. Up to $1,500 [1].\n2. Ratio 82.8% [1].")]           // the numbers of a list
    [InlineData("At 75, you can still buy it [1].")]                    // from the question
    public async Task Known_figures_go_on_to_the_model(string answer) =>
        Assert.True((await CheckAsync(new FakeChatClient(Supported), answer)).IsGrounded);

    [Theory]
    [InlineData(1, "false")]
    [InlineData(0, "true")]
    [InlineData(2, "true")]   // this source doesn't exist
    public async Task A_claim_without_support_is_a_problem(int source, string supported)
    {
        var reply = $$"""{"claims":[{"text":"Every ring is covered","evidence":"Only stolen rings","source":{{source}},"isSupported":{{supported}}}]}""";

        var result = await CheckAsync(new FakeChatClient(reply), "Every ring is covered [1].");

        Assert.Equal("1 of 1 claims not supported", result.Reason);
        Assert.Contains("Only stolen rings", Assert.Single(result.Problems));
    }

    [Fact]
    public async Task The_model_learns_which_source_it_forgot_to_cite()
    {
        const string Reply = """{"claims":[{"text":"Hail is covered","evidence":"Hail is covered","source":2,"isSupported":true}]}""";
        Source[] sources = [new(1, FakeDocumentSearch.Chunk("Fire is covered.")), new(2, FakeDocumentSearch.Chunk("Hail is covered."))];

        var result = await new GroundingChecker(new FakeChatClient(Reply))
            .CheckAsync("Hail?", "Hail is covered [1].", sources, TestContext.Current.CancellationToken);

        Assert.Contains("Source [2] supports this", Assert.Single(result.Problems));
    }

    [Theory]
    [InlineData("HO-120 costs $1,500", "HO-120: 82.8% of its value", false)]      // the amount belongs to something else
    [InlineData("With $1,500 or less, we pay", "With less, we pay", true)]        // the amount is in the sentence before
    [InlineData("In the 2009 edition, it is $1,500", "It is $1500", true)]        // the year is in the title
    [InlineData("Up to $1,500 [1]", "Jewelry up to $1,500", true)]
    public async Task Code_compares_the_figures_of_a_claim_with_its_evidence(string claim, string evidence, bool isGrounded)
    {
        var reply = $$"""{"claims":[{"text":"{{claim}}","evidence":"{{evidence}}","source":1,"isSupported":true}]}""";

        Assert.Equal(isGrounded, (await CheckAsync(new FakeChatClient(reply), "Up to $1,500 [1].")).IsGrounded);
    }

    [Fact]
    public async Task An_answer_without_claims_is_not_accepted() =>
        Assert.False((await CheckAsync(new FakeChatClient("""{"claims":[]}"""), "It depends [1].")).IsGrounded);

    [Fact]
    public async Task If_the_check_fails_the_answer_is_not_shown()
    {
        await Assert.ThrowsAsync<RagException>(() => CheckAsync(new FailingChatClient(new HttpRequestException()), "It is covered [1]."));
        await Assert.ThrowsAsync<RagException>(() => CheckAsync(new FakeChatClient("not JSON"), "It is covered [1]."));
    }

    private static Task<GroundingResult> CheckAsync(Microsoft.Extensions.AI.IChatClient model, string answer) =>
        new GroundingChecker(model).CheckAsync(
            "Can I buy it at 75?", answer,
            [new Source(1, FakeDocumentSearch.Chunk("Jewelry up to $1,500. HO-120 covers more. The ratio is 82.8%.", "Home policy (2009 edition)"))],
            TestContext.Current.CancellationToken);
}
