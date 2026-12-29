using Rag.Core.Federation;
using Rag.Core.Search;

namespace Rag.Core.Routing;

/// <summary>Everything that one search found for a question.</summary>
/// <param name="Question">Complete without the chat before it.</param>
/// <param name="Documents">Best first.</param>
public sealed record FoundSources(string Question, IReadOnlyList<SearchResult> Documents)
{
    /// <summary>Results from the customer database. One with 0 rows is a result too.</summary>
    public IReadOnlyList<SearchResult> Records { get; init; } = [];

    /// <summary>Previews of websites.</summary>
    public IReadOnlyList<SearchResult> Pages { get; init; } = [];

    /// <summary>The user wanted to change customer records.</summary>
    public bool ChangeRefused { get; init; }

    /// <summary>Chosen sources that failed. Asking them again would only take time.</summary>
    public IReadOnlyList<IKnowledgeSource> Unavailable { get; init; } = [];

    /// <summary>Sentences for the user about what couldn't be searched.</summary>
    public IReadOnlyList<string> Notes { get; init; } = [];
}
