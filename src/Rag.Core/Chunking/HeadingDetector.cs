using System.Text.RegularExpressions;
using Rag.Core.Parsing;

namespace Rag.Core.Chunking;

/// <param name="Level">1 for "4 Events we cover", 2 for "4.2 Water damage".</param>
public sealed record Heading(string Text, int Level);

/// <summary>Finds headings by two signs together: a section number, and a font that stands out.</summary>
/// <remarks>
/// One sign isn't enough. "1. Call the police" in a list has a number, and a cover title has a large font.
/// </remarks>
public static partial class HeadingDetector
{
    private const double SizeTolerance = 0.5;

    public static Heading? Detect(TextLine line, double bodyFontSize)
    {
        var match = Numbered.Match(line.Text);
        var standsOut = line.IsBold || line.FontSize > bodyFontSize + SizeTolerance;

        return match.Success && standsOut
            ? new Heading(line.Text, match.Groups["number"].Value.Split('.').Length)
            : null;
    }

    [GeneratedRegex(@"^(?<number>\d+(\.\d+)*)\.?\s+\p{Lu}")]
    private static partial Regex Numbered { get; }
}
