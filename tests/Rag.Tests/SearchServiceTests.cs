using Qdrant.Client.Grpc;
using Rag.Core.Access;
using Rag.Core.Search;

namespace Rag.Tests;

public class SearchServiceTests
{
    private static readonly UserAccess User = new("US business user", "business_user", "US");

    [Fact]
    public void Filters_are_added_to_the_access_rules_and_never_replace_them()
    {
        var required = AccessRules.RequiredFilter(User).Must;
        var filter = SearchService.BuildFilter(User, new SearchRequest("Question", Product: "home", Category: "financial"));

        // Every condition is in Must, so each one can only remove results.
        Assert.Equal(required, filter.Must.Take(required.Count));
        Assert.Equal(["product_type", "category"], filter.Must.Skip(required.Count).Select(condition => condition.Field.Key));
        Assert.Empty(filter.Should);
        Assert.Empty(filter.MustNot);
    }

    [Fact]
    public void Both_kinds_of_query_carry_the_filter()
    {
        var filter = AccessRules.RequiredFilter(User);

        Assert.Equal(filter, SearchService.SemanticQuery("us_policies", [0.1f], filter, 5).Filter);
        Assert.Equal(filter, SearchService.KeywordQuery("us_policies", "flood", filter, 5).Filter);
    }

    [Fact]
    public void Only_semantic_search_has_a_minimum_score()
    {
        Assert.Equal(SearchService.MinimumScore, SearchService.SemanticQuery("us_policies", [0.1f], new Filter(), 5).ScoreThreshold);
        Assert.False(SearchService.KeywordQuery("us_policies", "flood", new Filter(), 5).HasScoreThreshold);
    }

    [Fact]
    public void Callers_name_a_user_but_cannot_choose_a_collection_or_filter()
    {
        var parameters = typeof(SearchService).GetMethod(nameof(SearchService.SearchAsync))!.GetParameters();

        Assert.Equal([typeof(UserAccess), typeof(SearchRequest), typeof(CancellationToken)], parameters.Select(parameter => parameter.ParameterType));
    }
}
