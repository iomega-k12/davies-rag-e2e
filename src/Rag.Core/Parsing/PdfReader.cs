using UglyToad.PdfPig;
using UglyToad.PdfPig.Content;
using UglyToad.PdfPig.DocumentLayoutAnalysis.WordExtractor;

namespace Rag.Core.Parsing;

/// <summary>Reads a PDF line by line. A PDF stores words and positions, not lines, paragraphs or headings.</summary>
public static class PdfReader
{
    // Positions are in points (72 per inch), measured from the bottom of the page.
    private const double FooterHeight = 60;
    private const double SameLineTolerance = 2;

    // Lines of one paragraph are about 1.15 font sizes apart. A larger gap means a new paragraph.
    private const double ParagraphGap = 1.5;

    public static ParsedDocument Read(string path)
    {
        using var pdf = PdfDocument.Open(path);
        var lines = new List<TextLine>();
        foreach (var page in pdf.GetPages())
            AddPage(lines, page);
        return new ParsedDocument(lines, pdf.NumberOfPages);
    }

    private static void AddPage(List<TextLine> lines, Page page)
    {
        double? previousY = null;
        foreach (var words in GroupIntoLines(page))
        {
            var first = words[0].Letters[0];
            var y = Baseline(words[0]);
            var size = Math.Round(first.PointSize, 1);

            // At the top of a page there is no gap to measure. A finished sentence is the best sign of a new paragraph.
            var startsParagraph = previousY is { } above
                ? above - y > ParagraphGap * size
                : lines.Count == 0 || lines[^1].Text[^1] is '.' or ':' or ';' or '?' or '!';

            var isBold = words.All(word => word.FontName?.Contains("Bold", StringComparison.OrdinalIgnoreCase) == true);
            lines.Add(new TextLine(string.Join(' ', words.Select(word => word.Text)), page.Number, size, isBold, startsParagraph));
            previousY = y;
        }
    }

    private static IEnumerable<List<Word>> GroupIntoLines(Page page)
    {
        var line = new List<Word>();
        // PdfPig's default word finder can miss the space after a single digit, so "1 Events" becomes "1Events".
        var words = page.GetWords(NearestNeighbourWordExtractor.Instance)
            .Where(word => !string.IsNullOrWhiteSpace(word.Text) && Baseline(word) > FooterHeight)
            .OrderByDescending(Baseline);

        foreach (var word in words)
        {
            if (line.Count > 0 && Baseline(line[0]) - Baseline(word) > SameLineTolerance)
            {
                yield return LeftToRight(line);
                line = [];
            }
            line.Add(word);
        }

        if (line.Count > 0)
            yield return LeftToRight(line);
    }

    private static List<Word> LeftToRight(List<Word> line) => [.. line.OrderBy(word => word.BoundingBox.Left)];

    private static double Baseline(Word word) => word.Letters[0].StartBaseLine.Y;
}
