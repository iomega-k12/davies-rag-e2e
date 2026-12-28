using Rag.Core.Context;
using Rag.Core.Search;

namespace Rag.Tests;

public class ContextBuilderTests
{
    private const string Old = "Home policy (2009 edition)";

    /// <summary>About 900 tokens, so that 3 of them fit into the limit.</summary>
    private static string Long(string start) => start + string.Concat(Enumerable.Repeat(" The cover ends.", 225));

    [Fact]
    public async Task Whole_chunks_are_added_best_first_until_the_limit()
    {
        var context = await BuildAsync(null, Chunk(Long("A"), 5), Chunk(Long("B"), 4), Chunk(Long("C"), 3), Chunk(Long("D"), 2), Chunk("Small", 1));

        Assert.Equal(["A", "B", "C", "S"], context.Chunks.Select(chunk => chunk.Text[..1]));
        Assert.InRange(context.Tokens, 2500, ContextBuilder.TokenLimit);
        Assert.Equal(0, context.Shortened);
    }

    [Fact]
    public async Task One_chunk_always_remains() =>
        Assert.Single((await BuildAsync(null, Chunk(string.Concat(Enumerable.Repeat("cover ", 5000)), 1))).Chunks);

    [Fact]
    public async Task A_chunk_inside_another_one_is_left_out()
    {
        var context = await BuildAsync(null, Chunk("Flood isn't covered.", 3), Chunk("General.\nFlood  isn't\ncovered. Nor is war.", 2), Chunk("Same", 1), Chunk("Same", 0));

        Assert.Equal(["General.\nFlood  isn't\ncovered. Nor is war.", "Same"], context.Chunks.Select(chunk => chunk.Text));
    }

    [Fact]
    public async Task The_best_chunks_of_both_editions_come_first()
    {
        var context = await BuildAsync(null, Chunk("Current 1", 5), Chunk("Current 2", 4), Chunk("Other", 3, "Travel policy"),
            Chunk("Old 1", -6, Old), Chunk("Old 2", -7, Old), Chunk("Old 3", -8, Old), Chunk("Old 4", -9, Old));
        Assert.Equal(["Current 1", "Old 1", "Old 2", "Old 3", "Current 2", "Other", "Old 4"], context.Chunks.Select(chunk => chunk.Text));

        // The question is about travel, so the editions of the home policy don't matter.
        context = await BuildAsync(null, Chunk("Other", 5, "Travel policy"), Chunk("Current", 4), Chunk("Old", 3, Old));
        Assert.Equal(["Other", "Current", "Old"], context.Chunks.Select(chunk => chunk.Text));
    }

    [Fact]
    public async Task Important_chunks_over_the_limit_are_shortened()
    {
        var model = new FakeChatClient("""{"keep":[1]}""");
        var context = await BuildAsync(model, Chunk(Long("A"), 5), Chunk(Long("B"), 4), Chunk(Long("C"), 3), Chunk("War. Not this.", 2), Chunk(Long("D"), 1), Chunk(Long("Weak"), -1));

        // The weak one isn't worth a call. "C" was whole before, and shares the free room now.
        Assert.DoesNotContain("Weak", model.Requests[0][1].Text);
        Assert.Equal(["A", "B", "W", "C"], context.Chunks.Select(chunk => chunk.Text[..1]));
        Assert.Equal(1, context.Shortened);
        Assert.True(context.Tokens <= ContextBuilder.TokenLimit && context.TokensBefore > ContextBuilder.TokenLimit);
    }

    [Fact]
    public async Task Without_need_or_without_a_ranking_no_model_is_called()
    {
        var model = new FakeChatClient();
        await BuildAsync(model, Chunk("Small", 5));
        await new ContextBuilder(new ContextCompressor(model)).BuildAsync(
            "Q", [.. Enumerable.Range(0, 6).Select(i => Chunk(Long($"{i}"), 1))], isRanked: false, TestContext.Current.CancellationToken);

        Assert.Empty(model.Requests);
    }

    private static SearchResult Chunk(string text, float score, string title = "Home policy") => FakeDocumentSearch.Chunk(text, title) with { Score = score };

    private static Task<BuiltContext> BuildAsync(FakeChatClient? model, params SearchResult[] chunks) =>
        new ContextBuilder(model is null ? null : new ContextCompressor(model)).BuildAsync("Q", chunks, isRanked: true, TestContext.Current.CancellationToken);
}
