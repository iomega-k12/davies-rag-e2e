using Rag.Core.Chunking;
using Rag.Core.Parsing;

namespace Rag.Tests;

public class FixedSizeChunkerTests
{
    [Theory]
    [InlineData(1, 1)]
    [InlineData(250, 1)]
    [InlineData(251, 2)]
    [InlineData(460, 2)]
    [InlineData(461, 3)]
    public void Splits_by_number_of_words(int words, int expectedChunks) =>
        Assert.Equal(expectedChunks, Split(Page(1, 1, words)).Count);

    [Fact]
    public void Repeats_40_words_and_loses_nothing()
    {
        var chunks = Split(Page(1, 1, 600));

        var first = BodyOf(chunks[0]).Split(' ');
        var second = BodyOf(chunks[1]).Split(' ');
        Assert.Equal(first[^40..], second[..40]);
        Assert.Equal(Enumerable.Range(1, 600), chunks.SelectMany(chunk => BodyOf(chunk).Split(' ')).Select(int.Parse).Distinct());
    }

    [Fact]
    public void Cites_the_page_where_the_chunk_starts()
    {
        var chunks = Split(Page(1, 1, 200), Page(2, 201, 200));

        Assert.Equal([1, 2], chunks.Select(chunk => chunk.Page));
        Assert.Equal(["Scanned page 1", "Scanned page 2"], chunks.Select(chunk => chunk.Section));
        Assert.All(chunks, chunk => Assert.Equal("fixed", chunk.Strategy));
    }

    [Fact]
    public void An_empty_scan_gives_no_chunks() => Assert.Empty(Split(new OcrPage(1, "", 0)));

    [Fact]
    public void Starts_every_chunk_with_the_title() =>
        Assert.All(Split(Page(1, 1, 600)), chunk => Assert.StartsWith("Old policy (2009 edition)\n\n", chunk.Text));

    [Fact]
    public void Leaves_the_title_out_of_the_embedding() =>
        Assert.All(Split(Page(1, 1, 600)), chunk => Assert.Equal(BodyOf(chunk), chunk.EmbeddingText));

    private static List<Chunk> Split(params OcrPage[] pages) => FixedSizeChunker.Split(pages, "Old policy (2009 edition)");

    private static string BodyOf(Chunk chunk) => chunk.Text[(chunk.Text.IndexOf("\n\n", StringComparison.Ordinal) + 2)..];

    private static OcrPage Page(int number, int first, int count) =>
        new(number, string.Join(' ', Enumerable.Range(first, count)), 1);
}
