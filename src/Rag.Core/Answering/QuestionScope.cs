using System.Text.RegularExpressions;
using Rag.Core.Context;
using Rag.Core.Search;

namespace Rag.Core.Answering;

/// <summary>Leaves out chunks about another region or edition than the one the question names.</summary>
/// <remarks>
/// Example: a user in Europe asks about the US policy. Search finds only European sources, and the model
/// sometimes answered from them. Financial reports cover all regions, so they stay.
/// This only narrows the results. What a user may see is decided before the search.
/// </remarks>
internal static partial class QuestionScope
{
    public static IReadOnlyList<SearchResult> Narrow(string question, IReadOnlyList<SearchResult> chunks)
    {
        // "Does my policy cover a trip to the US?" names a place, not a policy. So "policy" must follow closely.
        var regions = NamedRegion.Matches(question).Select(match => match.Groups[1].Value).ToHashSet();
        if (regions.Count == 1)
            chunks = [.. chunks.Where(chunk => regions.Contains(chunk.Region) || chunk.Region is not ("US" or "EU"))];

        var named = chunks.Select(chunk => (Title: PolicyTitle.Parse(chunk.Title), chunk.Region))
            .Where(old => old.Title.Year is { } year && NamesEdition(question, year))
            .Select(old => (old.Title.Policy, old.Region)).ToHashSet();
        return [.. chunks.Where(chunk => !(PolicyTitle.Parse(chunk.Title) is { Year: null } current && named.Contains((current.Policy, chunk.Region))))];
    }

    /// <summary>"The 2009 edition" names one. "My roof was built in 2009" doesn't.</summary>
    private static bool NamesEdition(string question, string year) =>
        Regex.IsMatch(question, $@"\b{year}\s+(\w+\s+){{0,2}}(edition|version|policy)\b|\b(edition|version|policy)\s+(of|from)\s+{year}\b", RegexOptions.IgnoreCase);

    [GeneratedRegex(@"\b(US|EU)\s+(?:\w+\s+){0,2}(?:policy|policies|insurance)\b")]
    private static partial Regex NamedRegion { get; }
}
