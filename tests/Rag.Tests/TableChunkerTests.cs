using Rag.Core.Chunking;
using Rag.Core.Parsing;

namespace Rag.Tests;

public class TableChunkerTests
{
    private static readonly TextLine Heading = new("3 Cover", 1, 14, true, true);
    private static readonly TextLine Text = new("The table shows your limits.", 1, 10.5, false, true);
    private static readonly TextLine Title = new("Limits", 1, 10.5, true, true);

    [Fact]
    public void A_table_gets_its_own_chunk_with_the_column_name_beside_every_figure()
    {
        var table = new ParsedTable(3, ["Cover", "Limit", "Deductible"], [new(1, ["Collision", "$50,000", "$500"]), new(1, ["Glass", "$1,000", ""])]);

        var chunks = Split([Heading, Text, Title], table);

        Assert.Equal(["heading", "table"], chunks.Select(chunk => chunk.Strategy));
        Assert.Equal("3 Cover\n\nThe table shows your limits.", chunks[0].Text);
        Assert.Equal("3 Cover\n\nLimits\nCollision | Limit: $50,000 | Deductible: $500\nGlass | Limit: $1,000", chunks[1].Text);
        Assert.Equal("3 Cover", chunks[1].Section);
    }

    [Fact]
    public void A_heading_directly_above_a_table_stays_a_heading()
    {
        var chunk = Assert.Single(Split([Heading], new ParsedTable(1, ["Cover", "Limit"], [new(1, ["Fire", "$5"])])));

        Assert.Equal("3 Cover\n\nFire | Limit: $5", chunk.Text);
    }

    [Fact]
    public void A_long_table_splits_between_rows_and_repeats_its_headings_and_title()
    {
        var rows = Enumerable.Range(1, 200).Select(i => new TableRow(i <= 100 ? 1 : 2, [$"Row {i}", $"${i}"])).ToList();

        var chunks = Split([Heading, Text, Title], new ParsedTable(3, ["Cover", "Limit"], rows)).Skip(1).ToList();

        Assert.True(chunks.Count > 1);
        Assert.All(chunks, chunk => Assert.StartsWith("3 Cover\n\nLimits\nRow ", chunk.Text));
        Assert.Equal(
            Enumerable.Range(1, 200).Select(i => $"Row {i} | Limit: ${i}"),
            chunks.SelectMany(chunk => chunk.Text.Split('\n').Skip(3)));
        Assert.Equal([1, 2], chunks.Select(chunk => chunk.Page).Distinct());
    }

    [Fact]
    public void A_table_belongs_to_the_section_it_is_printed_in()
    {
        var next = Heading with { Text = "4 Claims" };

        var chunks = Split([Heading, Text, Title, next, Text], new ParsedTable(3, ["Cover", "Limit"], [new(1, ["Fire", "$5"])]));

        Assert.Equal(["3 Cover", "3 Cover", "4 Claims"], chunks.Select(chunk => chunk.Section));
    }

    private static List<Chunk> Split(TextLine[] lines, params ParsedTable[] tables) =>
        HeadingChunker.Split(new ParsedDocument(lines, 2, tables, []));
}
