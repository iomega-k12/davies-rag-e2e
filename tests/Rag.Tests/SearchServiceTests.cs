using Rag.Core.Search;

namespace Rag.Tests;

public class SearchServiceTests
{
    [Fact]
    public void Every_search_is_limited_to_active_chunks()
    {
        var condition = Assert.Single(SearchService.RequiredFilter().Must).Field;

        Assert.Equal("is_active", condition.Key);
        Assert.True(condition.Match.Boolean);
    }

    [Fact]
    public void Callers_cannot_pass_their_own_filter()
    {
        var parameters = typeof(SearchService).GetMethod(nameof(SearchService.SearchAsync))!.GetParameters();

        Assert.Equal(["collection", "question", "limit"], parameters.Select(parameter => parameter.Name));
    }
}
