using Qdrant.Client.Grpc;
using Rag.Core.Search;

namespace Rag.Tests;

public class SearchServiceTests
{
    private static QueryPoints Query(SearchMode mode) =>
        SearchService.BuildQuery("us_policies", "Is flood covered?", [0.1f, 0.2f], mode, limit: 5);

    [Theory]
    [InlineData(SearchMode.Semantic)]
    [InlineData(SearchMode.Keyword)]
    [InlineData(SearchMode.Hybrid)]
    public void Every_search_is_limited_to_active_chunks(SearchMode mode)
    {
        var query = Query(mode);

        // Hybrid runs two searches of its own, and each needs the filter too.
        Assert.All([query.Filter, .. query.Prefetch.Select(prefetch => prefetch.Filter)], filter =>
        {
            var condition = Assert.Single(filter.Must).Field;
            Assert.Equal("is_active", condition.Key);
            Assert.True(condition.Match.Boolean);
        });
    }

    [Fact]
    public void Semantic_search_leaves_out_weak_matches() =>
        Assert.Equal(SearchService.MinimumScore, Query(SearchMode.Semantic).ScoreThreshold);

    [Fact]
    public void Keyword_search_has_no_minimum_score()
    {
        var query = Query(SearchMode.Keyword);

        Assert.False(query.HasScoreThreshold);
        Assert.Equal("text", query.Using);
    }

    [Fact]
    public void Hybrid_search_leaves_out_weak_semantic_matches_before_merging()
    {
        var query = Query(SearchMode.Hybrid);

        Assert.Equal(2, query.Prefetch.Count);
        Assert.Equal(SearchService.MinimumScore, query.Prefetch[0].ScoreThreshold);
        Assert.False(query.Prefetch[1].HasScoreThreshold);
        Assert.Equal("text", query.Prefetch[1].Using);
        Assert.False(query.HasScoreThreshold);
        Assert.Equal(SearchService.FusionK, query.Query.Rrf.K);
    }

    [Fact]
    public void Callers_cannot_pass_their_own_filter()
    {
        var parameters = typeof(SearchService).GetMethod(nameof(SearchService.SearchAsync))!.GetParameters();

        Assert.Equal(["collection", "question", "mode", "limit"], parameters.Select(parameter => parameter.Name));
    }
}
