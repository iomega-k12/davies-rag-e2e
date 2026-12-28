using Rag.Core.Chunking;
using Rag.Core.Parsing;

namespace Rag.Tests;

public class HeadingChunkerTests
{
    [Fact]
    public void Makes_one_chunk_per_section_and_starts_it_with_its_headings()
    {
        var chunks = Split(Heading("4 Events", 2), Heading("4.1 Fire", 2), Body("We cover fire.", 2), Heading("4.2 Water", 3), Body("We cover burst pipes.", 3));

        Assert.Equal(["4 Events\n4.1 Fire\n\nWe cover fire.", "4 Events\n4.2 Water\n\nWe cover burst pipes."], chunks.Select(chunk => chunk.Text));
        Assert.Equal(["4.1 Fire", "4.2 Water"], chunks.Select(chunk => chunk.Section));
        Assert.Equal([2, 3], chunks.Select(chunk => chunk.Page));
        Assert.Equal([1, 2], chunks.Select(chunk => chunk.Index));
    }

    [Fact]
    public void Text_before_the_first_heading_becomes_the_cover_chunk()
    {
        var chunks = Split(Body("Welcome.", 1), Heading("1 About", 2), Body("This is your policy.", 2));

        Assert.Equal(["Cover", "1 About"], chunks.Select(chunk => chunk.Section));
        Assert.Equal("Welcome.", chunks[0].Text);
    }

    [Theory]
    [InlineData(400, 1)]
    [InlineData(401, 2)]
    public void Splits_only_above_400_words(int words, int expectedChunks) =>
        Assert.Equal(expectedChunks, Split(Heading("1 About", 1), Body(Words(words - 100), 1), Body(Words(100), 1)).Count);

    [Fact]
    public void Splits_between_paragraphs_repeats_the_heading_and_loses_nothing()
    {
        string[] paragraphs = [Words(250, "a"), Words(200, "b"), Words(150, "c")];

        var chunks = Split([Heading("5 Exclusions", 1), .. paragraphs.Select((text, i) => Body(text, i + 1))]);

        Assert.Equal(2, chunks.Count);
        Assert.All(chunks, chunk => Assert.StartsWith("5 Exclusions\n\n", chunk.Text));
        Assert.Equal([1, 2], chunks.Select(chunk => chunk.Page));
        Assert.Equal(string.Join("\n\n", paragraphs), string.Join("\n\n", chunks.Select(BodyOf)));
    }

    [Fact]
    public void Splits_a_very_long_paragraph_after_a_sentence()
    {
        var text = $"{Words(300, "a")}. {Words(300, "b")}.";

        var chunks = Split(Heading("1 About", 1), Body(text, 1));

        Assert.Equal([$"{Words(300, "a")}.", $"{Words(300, "b")}."], chunks.Select(BodyOf));
    }

    [Fact]
    public void Joins_a_paragraph_that_continues_on_the_next_page()
    {
        var chunks = Split(Heading("1 About", 1), Body("We cover", 1), Body("your home.", 2) with { StartsParagraph = false });

        Assert.Equal("1 About\n\nWe cover your home.", Assert.Single(chunks).Text);
        Assert.Equal(1, chunks[0].Page);
    }

    [Fact]
    public void Joins_a_code_that_is_broken_across_two_lines()
    {
        var chunks = Split(Heading("1 About", 1), Body("Add cover HO-", 1), Body("110 at any time.", 1) with { StartsParagraph = false });

        Assert.Equal("1 About\n\nAdd cover HO-110 at any time.", Assert.Single(chunks).Text);
    }

    private static List<Chunk> Split(params TextLine[] lines) => HeadingChunker.Split(new ParsedDocument(lines, 1, [], []));

    private static TextLine Heading(string text, int page) => new(text, page, 14, true, true);
    private static TextLine Body(string text, int page) => new(text, page, 10.5, false, true);
    private static string Words(int count, string word = "word") => string.Join(' ', Enumerable.Repeat(word, count));
    private static string BodyOf(Chunk chunk) => chunk.Text[(chunk.Text.IndexOf("\n\n", StringComparison.Ordinal) + 2)..];
}
