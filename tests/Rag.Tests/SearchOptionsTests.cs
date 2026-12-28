using Rag.Cli.Commands;
using Rag.Core.Search;

namespace Rag.Tests;

public class SearchOptionsTests
{
    [Fact]
    public void Hybrid_is_the_default()
    {
        var options = SearchOptions.Parse(["Is", "flood", "covered?"]);

        Assert.Equal("Is flood covered?", options!.Question);
        Assert.Equal([SearchMode.Hybrid], options.Modes);
    }

    [Theory]
    [InlineData("semantic", SearchMode.Semantic)]
    [InlineData("keyword", SearchMode.Keyword)]
    [InlineData("HYBRID", SearchMode.Hybrid)]
    public void One_mode_can_be_chosen(string name, SearchMode expected)
    {
        var options = SearchOptions.Parse(["--mode", name, "HO-110"]);

        Assert.Equal("HO-110", options!.Question);
        Assert.Equal([expected], options.Modes);
    }

    [Fact]
    public void All_shows_every_mode() =>
        Assert.Equal(Enum.GetValues<SearchMode>(), SearchOptions.Parse(["--mode", "all", "HO-110"])!.Modes);

    [Theory]
    [InlineData]
    [InlineData(" ")]
    [InlineData("--mode")]
    [InlineData("--mode", "keyword")]
    [InlineData("--mode", "fuzzy", "HO-110")]
    [InlineData("--mode", "1", "HO-110")]
    public void Anything_else_shows_the_help(params string[] words) => Assert.Null(SearchOptions.Parse(words));
}
