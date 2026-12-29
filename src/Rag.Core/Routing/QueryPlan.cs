using Rag.Core.WebSearch;

namespace Rag.Core.Routing;

/// <summary>What to search for, and where. It has been checked, so it can only narrow what the user may see.</summary>
/// <param name="Question">Complete without the chat before it.</param>
/// <param name="MoreSearches">Up to 2 versions in the words that insurance documents use.</param>
/// <param name="Sources">Names from the <see cref="SourceCatalog"/>.</param>
/// <param name="Product">A filter that the question implies, or null.</param>
/// <param name="IsNarrowed">True if the planner left out documents that the user may see.</param>
public sealed record QueryPlan(
    string Question, IReadOnlyList<string> MoreSearches, IReadOnlyList<string> Sources, string? Product, bool IsNarrowed)
{
    /// <summary>False if the question may still need the chat before it, such as "What about travel?". Then its answer can't be reused.</summary>
    public bool IsComplete { get; init; } = true;

    /// <summary>Set if the user asked for an online search. Code decides that, not the planner.</summary>
    public WebSearchRequest? Web { get; init; }

    /// <summary>True if the customer database is asked too.</summary>
    public bool UsesDatabase => Sources.Contains(DocumentSource.CustomerDatabase);

    /// <summary>True if the assistant's tools can answer the question, or a part of it.</summary>
    public bool UsesTools => Sources.Contains(DocumentSource.AssistantTools);

    /// <summary>False if there is nothing to search, because the tools can answer everything.</summary>
    public bool NeedsSearch => !UsesTools || UsesDatabase || Documents.Count > 0 || Web is not null;

    /// <summary>The sources that are searched in Qdrant.</summary>
    public IReadOnlyList<string> Documents => [.. Sources.Where(source => source is not (DocumentSource.CustomerDatabase or DocumentSource.AssistantTools))];

    /// <summary>The question as it is, in all documents the user may see. Customer records are only read if a plan asks for them.</summary>
    public static QueryPlan Everything(string question, IReadOnlyList<DocumentSource> allowed) =>
        new(question, [], [.. allowed.Where(source => source.IsDocuments).Select(source => source.Name)], null, IsNarrowed: false);
}
