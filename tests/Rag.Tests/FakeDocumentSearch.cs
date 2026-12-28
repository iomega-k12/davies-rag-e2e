using Rag.Core.Access;
using Rag.Core.Search;

namespace Rag.Tests;

/// <summary>Stands in for Qdrant and always finds the same chunks.</summary>
internal sealed class FakeDocumentSearch(params SearchResult[] results) : IDocumentSearch
{
    public static SearchResult Chunk(string text, string title = "Home policy", string file = "us-policies/us-home.pdf", string region = "US") =>
        new(0.5f, title, 8, "4.2 Water damage", text, "heading", file, region);

    public Task<IReadOnlyList<SearchResult>> SearchAsync(UserAccess user, SearchRequest request, CancellationToken cancel = default)
    {
        cancel.ThrowIfCancellationRequested();
        return Task.FromResult<IReadOnlyList<SearchResult>>(results);
    }
}
