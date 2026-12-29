using System.Text.RegularExpressions;
using Rag.Core.Context;

namespace Rag.Core.Answering;

/// <summary>A policy that appears in the sources as a current and as an old edition. Customers can have either one.</summary>
/// <param name="Title">The title without the edition.</param>
/// <param name="Year">The year of the old edition.</param>
internal sealed partial record PolicyEditions(string Title, string Year, IReadOnlyList<Source> Current, IReadOnlyList<Source> Old)
{
    /// <returns>Null if no policy appears in two editions.</returns>
    public static PolicyEditions? Find(IReadOnlyList<Source> sources) => (
        from source in sources
        group source by (PolicyTitle.Parse(source.Chunk.Title).Policy, source.Chunk.Region) into policy
        let old = policy.Where(source => PolicyTitle.Parse(source.Chunk.Title).Year is not null).ToList()
        let current = policy.Except(old).ToList()
        where old.Count > 0 && current.Count > 0
        select new PolicyEditions(policy.Key.Policy, PolicyTitle.Parse(old[0].Chunk.Title).Year!, current, old)).FirstOrDefault();

    /// <summary>Written by code, so nobody has to check it.</summary>
    public string NotFound => $"{Year} edition: I found no reliable answer for it. It can differ.";

    /// <summary>For the prompt, beside the question.</summary>
    public string Note =>
        $"\nNOTE: {Numbers(Current)} belong to the current {Title}, but {Numbers(Old)} to its {Year} edition. " +
        $"In \"answer\", use the current policy and don't mention the {Year} edition. " +
        $"In \"oldEdition\", write what {Numbers(Old)} say about the question, with their numbers. " +
        "If they don't answer it, leave it empty instead of saying so. Never copy a value from one to the other.\n";

    /// <summary>Decides whether the text about the old edition may be shown.</summary>
    /// <remarks>
    /// Models tend to copy the current value: "the 2009 limit is also $1,500", when it was $1,000. No instruction
    /// prevented that reliably. So every number must be in a cited source, and all cited sources must be of that edition.
    /// </remarks>
    public bool Supports(string text)
    {
        var cited = Citations.Find(text);
        if (cited.Count == 0 || !cited.IsSubsetOf(Old.Select(source => source.Number)))
            return false;

        var known = Old.Where(source => cited.Contains(source.Number)).SelectMany(source => Values(source.Chunk.Text)).Append(Year);
        return !Values(Citations.Remove(text)).Except(known).Any();
    }

    private static IEnumerable<string> Values(string text) => Number.Matches(text).Select(match => match.Value);

    private static string Numbers(IEnumerable<Source> sources) => string.Concat(sources.Select(source => $"[{source.Number}]"));

    [GeneratedRegex(@"\d+(?:[.,]\d+)*")]
    private static partial Regex Number { get; }
}
