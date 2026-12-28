namespace Rag.Core.Search;

/// <summary>What to look for. The filters are optional and can only narrow the results.</summary>
/// <param name="Product">For example "home" or "travel".</param>
/// <param name="Category">For example "us_policy" or "financial".</param>
public sealed record SearchRequest(
    string Question,
    SearchMode Mode = SearchMode.Hybrid,
    string? Product = null,
    string? Category = null,
    int Limit = 5);
