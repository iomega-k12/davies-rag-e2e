using System.Text.RegularExpressions;

namespace Rag.Core.Context;

/// <summary>Splits "Home Policy (2009 edition)" into the policy and its year. A current policy has no year.</summary>
internal readonly partial record struct PolicyTitle(string Policy, string? Year)
{
    public static PolicyTitle Parse(string title) =>
        Edition.Match(title) is { Success: true } edition ? new(title[..edition.Index], edition.Groups[1].Value) : new(title, null);

    [GeneratedRegex(@" \((\d{4}) edition\)$")]
    private static partial Regex Edition { get; }
}
