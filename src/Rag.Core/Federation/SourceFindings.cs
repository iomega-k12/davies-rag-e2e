using Rag.Core.Search;

namespace Rag.Core.Federation;

/// <summary>What one source found.</summary>
/// <param name="Detail">For the steps, for example "5 sources".</param>
public sealed record SourceFindings(IReadOnlyList<SearchResult> Results, string Detail)
{
    /// <summary>The user wanted to change data.</summary>
    public bool ChangeRefused { get; init; }

    /// <summary>A sentence for the end of the answer, or null.</summary>
    public string? Note { get; init; }
}
