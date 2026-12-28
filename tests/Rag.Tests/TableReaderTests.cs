using Rag.Core.Generation;
using Rag.Core.Parsing;

namespace Rag.Tests;

/// <summary>Puts tables in a small PDF and compares what is read back. Creating the PDF needs Windows fonts.</summary>
public sealed class TableReaderTests : IDisposable
{
    private readonly string _folder = Directory.CreateTempSubdirectory("rag-tests-").FullName;

    private static readonly OutlineTable Plain = new(
        "Limits", ["Cover", "Limit", "Deductible"],
        [["Collision with another vehicle or object", "$50,000 for each accident", "$500"], ["Optional cover AU-110", "$1,000", "None"]]);

    private static readonly OutlineTable Grouped = new(
        "Results", ["Segment", "Premium", "Claims", "Premium", "Claims"],
        [["US home", "$1m", "$2m", "$3m", "$4m"], ["EU home", "$5m", "$6m", "$7m", "$8m"]],
        [new("", 1), new("2024", 2), new("2025", 2)]);

    [Fact]
    public void Reads_a_plain_table() => AssertSame(Plain, Assert.Single(ReadBack(Plain).Tables));

    [Fact]
    public void Joins_two_header_rows()
    {
        var table = Assert.Single(ReadBack(Grouped).Tables);

        Assert.Equal(["Segment", "2024 / Premium", "2024 / Claims", "2025 / Premium", "2025 / Claims"], table.Columns);
        AssertSame(Grouped, table);
    }

    [Fact]
    public void Joins_a_table_that_continues_on_later_pages()
    {
        var rows = Enumerable.Range(1, 80).Select(i => new[] { $"Row {i}", $"${i}", $"${i}m", $"{i}%", $"{i} days" }).ToArray();
        var table = Assert.Single(ReadBack(Grouped with { Rows = rows }).Tables);

        AssertSame(Grouped with { Rows = rows }, table);
        Assert.True(table.Rows.Select(row => row.Page).Distinct().Count() > 1);
    }

    [Fact]
    public void Two_tables_with_the_same_columns_stay_separate() =>
        Assert.Equal(2, ReadBack(Plain, Plain with { Title = "Other limits" }).Tables.Count);

    [Fact]
    public void Keeps_the_text_around_the_table_and_removes_the_figures_from_it()
    {
        var lines = ReadBack(Plain).Lines.Select(line => line.Text).ToList();

        Assert.Contains("Text before the table.", lines);
        Assert.Contains("Text after the table.", lines);
        Assert.DoesNotContain(lines, line => line.Contains("$50,000"));
    }

    public void Dispose() => Directory.Delete(_folder, recursive: true);

    private static void AssertSame(OutlineTable expected, ParsedTable actual)
    {
        Assert.Equal(expected.FullColumns, actual.Columns);
        Assert.Equal(expected.Rows, actual.Rows.Select(row => row.Cells));
    }

    private ParsedDocument ReadBack(params OutlineTable[] tables)
    {
        var outline = new DocumentOutline(
            "Sample", "Northwind Mutual", "policy", "Write plainly.", "Letter", "us-policies", [],
            [
                new OutlineChapter("1", "Cover",
                [
                    new OutlineSection("1.1", "Limits", "", 50, [], tables),
                    new OutlineSection("1.2", "Notes", "", 50, []),
                ]),
            ]);
        var path = Path.Combine(_folder, "sample.pdf");
        DocumentPdfBuilder.Save(outline, new Dictionary<string, string> { ["1.1"] = "Text before the table.", ["1.2"] = "Text after the table." }, path);
        return PdfReader.Read(path);
    }
}
