using Rag.Core.Access;
using Rag.Core.Search;

namespace Rag.Api.Tests;

/// <summary>Stands in for Qdrant, and always finds the same chunk.</summary>
internal sealed class FakeSearch : IDocumentSearch
{
    public const string Text = "Water damage is covered up to $20,000.";

    public Task<IReadOnlyList<SearchResult>> SearchAsync(UserAccess user, SearchRequest request, CancellationToken cancel = default) =>
        Task.FromResult<IReadOnlyList<SearchResult>>([new(0.5f, "Home policy", 8, "4.2 Water damage", Text, "heading", "us-policies/us-home.pdf", "US")]);
}
