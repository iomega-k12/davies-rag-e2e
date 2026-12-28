using System.Text.RegularExpressions;

namespace Rag.Core.Answering;

/// <summary>Finds the source numbers in an answer, such as [1] or [1, 2].</summary>
internal static partial class Citations
{
    public static IReadOnlySet<int> Find(string text) => Citation.Matches(text)
        .SelectMany(match => match.Groups[1].Value.Split(','))
        .Select(int.Parse)
        .ToHashSet();

    public static string Remove(string text) => Citation.Replace(text, "");

    // At most 3 digits, so a year in brackets isn't taken for a source.
    [GeneratedRegex(@"\[(\d{1,3}(?:\s*,\s*\d{1,3})*)\]")]
    private static partial Regex Citation { get; }
}
