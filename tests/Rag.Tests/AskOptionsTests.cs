using Rag.Cli.Commands;

namespace Rag.Tests;

public class AskOptionsTests
{
    [Fact]
    public void Options_can_be_in_any_order()
    {
        var options = AskOptions.Parse(["--show-prompt", "--product", "Home", "--user", "us", "Is", "flood", "covered?"])!;

        Assert.Equal(new AskOptions("us", "Is flood covered?", "home", null, ShowPrompt: true), options);
        Assert.False(AskOptions.Parse(["--user", "us", "Flood?"])!.ShowPrompt);
    }

    [Fact]
    public void Online_search_can_be_switched_off() =>
        Assert.Equal((true, true), (AskOptions.Parse(["--user", "us", "--no-web", "Flood?"])!.NoWeb, AskOptions.Parse(["--user", "us", "--no-web", "Flood?"])!.UsesCache));

    [Fact]
    public void Without_a_question_it_is_a_chat() =>
        Assert.Equal(new AskOptions("us", "", "home"), AskOptions.Parse(["--user", "us", "--product", "home"]));

    [Theory]
    [InlineData("--no-cache")]
    [InlineData("--no-rerank")]
    [InlineData("--show-prompt")]
    [InlineData("--show-ranking")]
    [InlineData("--test-draft", "All is covered [1].")]
    public void Options_that_need_every_step_do_not_use_the_cache(params string[] option)
    {
        Assert.False(AskOptions.Parse(["--user", "us", .. option, "Flood?"])!.UsesCache);
        Assert.True(AskOptions.Parse(["--user", "us", "--product", "home", "Flood?"])!.UsesCache);
    }

    [Fact]
    public void A_test_draft_keeps_its_capital_letters()
    {
        var options = AskOptions.Parse(["--user", "US", "--test-draft", "Up to $50,000 [1].", "Ring?"])!;
        Assert.Equal(("us", "Up to $50,000 [1]."), (options.User, options.TestDraft));
    }

    [Theory]
    [InlineData]
    [InlineData("Flood?")]                                            // no user
    [InlineData("--user", "--show-prompt", "Flood?")]                 // forgotten value
    [InlineData("--show-prompt", "--show-prompt", "--user", "us", "Flood?")]
    [InlineData("--user", "us", "--mode", "all", "Flood?")]           // only for search
    public void Anything_else_shows_the_help(params string[] words) => Assert.Null(AskOptions.Parse(words));
}
