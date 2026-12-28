using System.Text.RegularExpressions;

namespace Rag.Core.Generation;

/// <summary>Finds amounts, percentages and codes that aren't in the outline. A writer, human or LLM, may have invented them.</summary>
/// <remarks>It only checks that a figure exists. It can't tell whether the sentence around it is true.</remarks>
public static partial class FigureChecker
{
    public static List<string> FindUnknown(string text, DocumentOutline outline)
    {
        var known = Figures(string.Join('\n', Sources(outline))).Select(Normalise).ToHashSet();
        return [.. Figures(text).Where(figure => !known.Contains(Normalise(figure))).Distinct()];
    }

    private static IEnumerable<string> Sources(DocumentOutline outline)
    {
        var tables = outline.Sections.SelectMany(section => section.Tables ?? []);
        return [outline.FullTitle, .. outline.Facts, .. tables.SelectMany(table => table.Rows).SelectMany(row => row)];
    }

    private static IEnumerable<string> Figures(string text) => Figure.Matches(text).Select(match => match.Value);

    /// <summary>"$2,400 million" and "$2,400m" are the same amount. So are "7 percent" and "7%".</summary>
    private static string Normalise(string figure) => figure
        .Replace("million", "m")
        .Replace("percent", "%")
        .Replace("per cent", "%")
        .Replace(" ", "");

    [GeneratedRegex(@"[$€]\d+(,\d{3})*(\.\d+)?(\s?(million|m)\b)?|\d+(\.\d+)?\s?(%|percent\b|per cent\b)|\b[A-Z]{2}-\d{3}\b")]
    private static partial Regex Figure { get; }
}
