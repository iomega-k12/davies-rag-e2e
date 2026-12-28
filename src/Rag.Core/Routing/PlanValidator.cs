using System.Text.RegularExpressions;

namespace Rag.Core.Routing;

/// <summary>Turns the model's draft into a plan that is safe to run. Whatever isn't allowed or doesn't exist is left out.</summary>
internal static partial class PlanValidator
{
    private const int MoreSearches = 2;

    /// <param name="history">The messages before the question. Empty for a first question.</param>
    public static QueryPlan Check(
        QueryPlanDraft draft, string question, IReadOnlyList<string> history, IReadOnlyList<DocumentSource> allowed, string? userProduct)
    {
        var known = Values(string.Join('\n', history.Append(question)));

        // A first question is already complete, so nobody rewrites it.
        var rewritten = draft.Question?.Trim() ?? "";
        var complete = history.Count > 0 && rewritten.Length > 0
            && Values(question).IsSubsetOf(Values(rewritten)) && Values(rewritten).All(IsKnown)
                ? rewritten
                : question;

        var searches = (draft.Searches ?? [])
            .Select(search => search?.Trim() ?? "")
            .Where(search => search.Length > 0 && Values(search).All(IsKnown))
            .Where(search => !search.Equals(complete, StringComparison.OrdinalIgnoreCase))
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .Take(MoreSearches);

        // Searching too much is only slow. Searching nothing would give a wrong "I don't know".
        var chosen = allowed.Where(source => draft.Sources?.Contains(source.Name) == true).ToList();
        if (chosen.Count == 0)
            chosen = [.. allowed];

        // The financial reports have no product, so this filter would hide all of them.
        var product = userProduct is null && chosen.All(source => source.Products.Contains(draft.Product)) ? draft.Product : null;

        return new QueryPlan(
            complete, [.. searches], [.. chosen.Select(source => source.Name)], product,
            IsNarrowed: product is not null || chosen.Count < allowed.Count);

        // "And the year before?" after a question about 2025 rightly becomes 2024.
        bool IsKnown(string value) => known.Contains(value)
            || (value.Length == 4 && int.TryParse(value, out var year) && (known.Contains($"{year - 1}") || known.Contains($"{year + 1}")));
    }

    /// <summary>Codes, amounts and dates. A rewrite must neither lose nor invent one.</summary>
    private static HashSet<string> Values(string text) =>
        Value.Matches(text).Select(match => match.Value).ToHashSet(StringComparer.OrdinalIgnoreCase);

    [GeneratedRegex(@"\b[a-z]{2,3}-\d+\b|\d+(?:[.,]\d+)*", RegexOptions.IgnoreCase)]
    private static partial Regex Value { get; }
}
