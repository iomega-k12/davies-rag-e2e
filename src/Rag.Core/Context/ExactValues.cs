using System.Text.RegularExpressions;

namespace Rag.Core.Context;

/// <summary>Finds codes, amounts and years: the parts of a text that must never get lost or changed.</summary>
internal static partial class ExactValues
{
    public static HashSet<string> Find(string text) =>
        Value.Matches(text).Select(match => match.Value).ToHashSet(StringComparer.OrdinalIgnoreCase);

    [GeneratedRegex(@"\b[a-z]{2,3}-\d+\b|\d+(?:[.,]\d+)*", RegexOptions.IgnoreCase)]
    private static partial Regex Value { get; }
}
