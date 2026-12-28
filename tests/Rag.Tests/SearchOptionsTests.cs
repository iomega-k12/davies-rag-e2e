using Rag.Cli.Commands;
using Rag.Core.Search;

namespace Rag.Tests;

public class SearchOptionsTests
{
    [Fact]
    public void Hybrid_without_filters_is_the_default()
    {
        var options = SearchOptions.Parse(["--user", "us", "Is", "flood", "covered?"])!;

        Assert.Equal("us", options.User);
        Assert.Equal("Is flood covered?", options.Question);
        Assert.Equal([SearchMode.Hybrid], options.Modes);
        Assert.Null(options.Product);
        Assert.Null(options.Category);
    }

    [Theory]
    [InlineData("semantic", SearchMode.Semantic)]
    [InlineData("keyword", SearchMode.Keyword)]
    [InlineData("HYBRID", SearchMode.Hybrid)]
    public void One_mode_can_be_chosen(string name, SearchMode expected) =>
        Assert.Equal([expected], SearchOptions.Parse(["--mode", name, "--user", "us", "HO-110"])!.Modes);

    [Fact]
    public void All_shows_every_mode() =>
        Assert.Equal(Enum.GetValues<SearchMode>(), SearchOptions.Parse(["--user", "us", "--mode", "all", "HO-110"])!.Modes);

    [Fact]
    public void Filters_can_be_combined()
    {
        var options = SearchOptions.Parse(["--product", "Home", "--user", "exec", "--category", "us_policy", "deductible"])!;

        Assert.Equal(("home", "us_policy", "deductible"), (options.Product, options.Category, options.Question));
    }

    [Theory]
    [InlineData]
    [InlineData("HO-110")]                                       // no user
    [InlineData("--user", "us")]                                 // no question
    [InlineData("--user", "us", " ")]
    [InlineData("--user")]
    [InlineData("--user", "--mode", "all", "HO-110")]            // forgotten value
    [InlineData("--user", "us", "--user", "exec", "HO-110")]     // two users
    [InlineData("--user", "us", "--mode", "fuzzy", "HO-110")]
    [InlineData("--user", "us", "--role", "executive", "HO-110")]
    public void Anything_else_shows_the_help(params string[] words) => Assert.Null(SearchOptions.Parse(words));
}
