using Rag.Core.Access;

namespace Rag.Core.Search;

/// <summary>Finds chunks that the user may see. Tests replace it with a fake, so they need no Qdrant.</summary>
public interface IDocumentSearch
{
    Task<IReadOnlyList<SearchResult>> SearchAsync(UserAccess user, SearchRequest request, CancellationToken cancel = default);
}
