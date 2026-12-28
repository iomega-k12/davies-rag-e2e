using Rag.Core.Search;

namespace Rag.Tests;

public class RankFusionTests
{
    [Fact]
    public void An_item_in_both_lists_beats_one_that_is_first_in_only_one()
    {
        var merged = RankFusion.Merge(item => item, ["a", "b"], ["c", "b"]);

        Assert.Equal("b", merged[0].Item);
        Assert.Equal(2f / 61, merged[0].Score, precision: 6);
        Assert.Equal(1f / 60, merged[1].Score, precision: 6);
        Assert.Equal(3, merged.Count);
    }

    [Fact]
    public void Empty_lists_give_an_empty_result() =>
        Assert.Empty(RankFusion.Merge<string, string>(item => item, [], []));

    [Fact]
    public void An_item_found_by_several_searches_appears_once_and_first() =>
        Assert.Equal(["b", "a", "c"], RankFusion.Merge(item => item, ["a", "b"], ["b"], ["c", "b"]).Select(entry => entry.Item));
}
