using Rag.Core.Answering;

namespace Rag.Core.Search;

/// <summary>What to look for. The filters are optional and can only narrow the results.</summary>
/// <param name="Product">For example "home" or "travel".</param>
/// <param name="Category">For example "us_policy" or "financial".</param>
/// <param name="Categories">The categories that the planner chose. Null means all that the user may see.</param>
/// <param name="MoreSearches">The same question in other words. All results are merged.</param>
public sealed record SearchRequest(
    string Question,
    SearchMode Mode = SearchMode.Hybrid,
    string? Product = null,
    string? Category = null,
    int Limit = 5,
    IReadOnlyList<string>? Categories = null,
    IReadOnlyList<string>? MoreSearches = null)
{
    /// <summary>How the user likes answers. It has no effect on the search.</summary>
    public AnswerStyle Style { get; init; }
}
