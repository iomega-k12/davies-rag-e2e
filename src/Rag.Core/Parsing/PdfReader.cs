using UglyToad.PdfPig;
using UglyToad.PdfPig.Content;
using UglyToad.PdfPig.DocumentLayoutAnalysis.WordExtractor;

namespace Rag.Core.Parsing;

/// <summary>Reads a PDF line by line. A PDF stores words and positions, not lines, paragraphs, headings or tables.</summary>
public static class PdfReader
{
    // Positions are in points (72 per inch), measured from the bottom of the page.
    private const double FooterHeight = 60;

    // Lines of one paragraph are about 1.15 font sizes apart. A larger gap means a new paragraph.
    private const double ParagraphGap = 1.5;

    /// <param name="findTables">False reads tables as ordinary text. Only the slice 4 sample does this, to show what goes wrong.</param>
    public static ParsedDocument Read(string path, bool findTables = true)
    {
        using var pdf = PdfDocument.Open(path, TableReader.Options);
        var lines = new List<TextLine>();
        var tables = new List<ParsedTable>();
        var imagePages = new List<int>();
        foreach (var page in pdf.GetPages())
        {
            // PdfPig's default word finder can miss the space after a single digit, so "1 Events" becomes "1Events".
            var words = page.GetWords(NearestNeighbourWordExtractor.Instance)
                .Where(word => !string.IsNullOrWhiteSpace(word.Text) && WordLines.Baseline(word) > FooterHeight)
                .ToList();
            if (words.Count == 0 && page.GetImages().Any())
                imagePages.Add(page.Number);
            AddPage(lines, tables, page.Number, words, findTables ? TableReader.Read(pdf, page.Number, words) : []);
        }
        return new ParsedDocument(lines, pdf.NumberOfPages, tables, imagePages);
    }

    private static void AddPage(
        List<TextLine> lines, List<ParsedTable> tables, int page, List<Word> words, List<PageTable> pageTables)
    {
        // Words inside a table are removed, so its figures aren't also stored as loose text.
        var tableWords = pageTables.SelectMany(table => TableReader.WordsInside(table.Box, words)).ToHashSet();
        var waiting = new Queue<PageTable>(pageTables);
        double? previousY = null;

        foreach (var line in WordLines.Group(words.Where(word => !tableWords.Contains(word))))
        {
            var y = WordLines.Baseline(line[0]);
            var followsTable = false;
            while (waiting.TryPeek(out var table) && table.Box.Bottom > y)
            {
                AddTable(tables, waiting.Dequeue(), lines.Count);
                followsTable = true;
            }

            var size = Math.Round(line[0].Letters[0].PointSize, 1);

            // At the top of a page there is no gap to measure. A finished sentence is the best sign of a new paragraph.
            var startsParagraph = followsTable || (previousY is { } above
                ? above - y > ParagraphGap * size
                : lines.Count == 0 || lines[^1].Text[^1] is '.' or ':' or ';' or '?' or '!');

            lines.Add(new TextLine(string.Join(' ', line.Select(word => word.Text)), page, size, WordLines.AreBold(line), startsParagraph));
            previousY = y;
        }

        while (waiting.TryDequeue(out var table))
            AddTable(tables, table, lines.Count);
    }

    private static void AddTable(List<ParsedTable> tables, PageTable found, int afterLine)
    {
        // The rest of a table: on a later page, no text in between, and the same columns.
        if (tables is [.., var last]
            && last.AfterLine == afterLine
            && last.Rows[^1].Page < found.Rows[0].Page
            && last.Columns.SequenceEqual(found.Columns))
        {
            tables[^1] = last with { Rows = [.. last.Rows, .. found.Rows] };
            return;
        }
        tables.Add(new ParsedTable(afterLine, found.Columns, found.Rows));
    }
}
