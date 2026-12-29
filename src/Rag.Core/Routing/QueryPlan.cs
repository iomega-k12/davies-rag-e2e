namespace Rag.Core.Routing;

/// <summary>What to search for, and where. It has been checked, so it can only narrow what the user may see.</summary>
/// <param name="Question">Complete without the chat before it.</param>
/// <param name="MoreSearches">Up to 2 versions in the words that insurance documents use.</param>
/// <param name="Sources">Names from the <see cref="SourceCatalog"/>.</param>
/// <param name="Product">A filter that the question implies, or null.</param>
/// <param name="IsNarrowed">True if the planner left something out that the user may see.</param>
public sealed record QueryPlan(
    string Question, IReadOnlyList<string> MoreSearches, IReadOnlyList<string> Sources, string? Product, bool IsNarrowed)
{
    /// <summary>False if the question may still need the chat before it, such as "What about travel?". Then its answer can't be reused.</summary>
    public bool IsComplete { get; init; } = true;

    /// <summary>The question as it is, in everything the user may see.</summary>
    public static QueryPlan Everything(string question, IReadOnlyList<DocumentSource> allowed) =>
        new(question, [], [.. allowed.Select(source => source.Name)], null, IsNarrowed: false);
}
