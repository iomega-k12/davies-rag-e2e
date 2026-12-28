using UglyToad.PdfPig.Content;

namespace Rag.Core.Parsing;

/// <summary>Puts words into lines by their position on the page.</summary>
internal static class WordLines
{
    // In points, 72 per inch.
    private const double SameLineTolerance = 2;

    /// <returns>Lines from top to bottom, each with its words from left to right.</returns>
    public static IEnumerable<List<Word>> Group(IEnumerable<Word> words)
    {
        var line = new List<Word>();
        foreach (var word in words.OrderByDescending(Baseline))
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

    public static double Baseline(Word word) => word.Letters[0].StartBaseLine.Y;

    public static bool AreBold(IEnumerable<Word> words) =>
        words.All(word => word.FontName?.Contains("Bold", StringComparison.OrdinalIgnoreCase) == true);

    private static List<Word> LeftToRight(List<Word> line) => [.. line.OrderBy(word => word.BoundingBox.Left)];
}
