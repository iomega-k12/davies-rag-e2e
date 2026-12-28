using Rag.Core.Search;

namespace Rag.Core.Reranking;

/// <summary>Sorts search results again, by how well each one answers the question.</summary>
public interface IReranker
{
    /// <returns>The same results, best first, each with its new score.</returns>
    IReadOnlyList<SearchResult> Rerank(string question, IReadOnlyList<SearchResult> results, CancellationToken cancel = default);
}
