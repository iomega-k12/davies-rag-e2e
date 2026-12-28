using Tabula;
using Tabula.Extractors;
using UglyToad.PdfPig;
using UglyToad.PdfPig.Content;
using UglyToad.PdfPig.Core;

namespace Rag.Core.Parsing;

/// <summary>One table on one page. A table that continues on the next page is found twice.</summary>
internal sealed record PageTable(PdfRectangle Box, IReadOnlyList<string> Columns, IReadOnlyList<TableRow> Rows);

/// <summary>Finds tables by their borders. Tabula finds the cells, and PdfPig supplies the words inside them.</summary>
/// <remarks>Tabula can lose the spaces between words, so its own text isn't used.</remarks>
internal static class TableReader
{
    /// <summary>Tabula needs this setting to see the borders.</summary>
    public static ParsingOptions Options => new() { ClipPaths = true };

    public static List<PageTable> Read(PdfDocument pdf, int page, IReadOnlyList<Word> words) =>
    [
        .. new SpreadsheetExtractionAlgorithm().Extract(ObjectExtractor.Extract(pdf, page))
            .Where(table => table is { RowCount: > 1, ColumnCount: > 1 })
            .Select(table => Build(table, page, words))
            .OrderByDescending(table => table.Box.Top),
    ];

    private static PageTable Build(Table table, int page, IReadOnlyList<Word> words)
    {
        // A merged cell covers several places. Tabula puts it in the first one and leaves empty cells without a size in the others.
        var rows = table.Rows.Select(row => row.Where(cell => cell.Width > 0).ToList()).Where(row => row.Count > 0).ToList();

        // Any row without merged cells shows where the columns are.
        var centres = rows.MaxBy(row => row.Count)!.Select(cell => (cell.Left + cell.Right) / 2).Order().ToList();

        var headerCount = Math.Max(1, rows.TakeWhile(row => IsHeader(row, words)).Count());
        var headers = rows[..headerCount].Select(row => ReadRow(row, centres, words)).ToList();
        var columns = centres.Select((_, i) => string.Join(" / ", headers.Select(row => row[i]).Where(text => text.Length > 0)));

        return new PageTable(
            table.BoundingBox,
            [.. columns],
            [.. rows[headerCount..].Select(row => new TableRow(page, ReadRow(row, centres, words)))]);
    }

    private static bool IsHeader(List<Cell> row, IReadOnlyList<Word> words) =>
        row.SelectMany(cell => WordsInside(cell.BoundingBox, words)).ToList() is { Count: > 0 } found && WordLines.AreBold(found);

    /// <summary>A cell that spans several columns gives its text to each of them.</summary>
    private static List<string> ReadRow(List<Cell> row, List<double> centres, IReadOnlyList<Word> words) =>
    [
        .. centres.Select(centre => row.Find(cell => cell.Left < centre && centre < cell.Right) is { } cell
            ? ReadCell(WordsInside(cell.BoundingBox, words))
            : ""),
    ];

    private static string ReadCell(IEnumerable<Word> words)
    {
        var text = "";
        foreach (var word in WordLines.Group(words).SelectMany(line => line))
        {
            // A cell can break after a hyphen, which would turn "AU-110" into "AU- 110".
            var joins = text.Length == 0 || (text.EndsWith('-') && !text.EndsWith(" -", StringComparison.Ordinal) && text.Length > 1);
            text += joins ? word.Text : " " + word.Text;
        }
        return text;
    }

    public static IEnumerable<Word> WordsInside(PdfRectangle box, IEnumerable<Word> words) =>
        words.Where(word => word.BoundingBox.Centroid is var centre
            && centre.X > box.Left && centre.X < box.Right && centre.Y > box.Bottom && centre.Y < box.Top);
}
