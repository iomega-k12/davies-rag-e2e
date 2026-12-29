using Rag.Core.Access;
using Rag.Core.Routing;
using Rag.Core.Search;

namespace Rag.Core.Federation;

/// <summary>The PDFs in Qdrant as a source.</summary>
public sealed class PolicyDocuments(IDocumentSearch search) : IKnowledgeSource
{
    public string Step => "Search";

    public string MissingNote => "The company documents can't be reached at the moment, so that part may be missing.";

    public bool IsChosen(QueryPlan plan) => plan.Documents.Count > 0;

    public Task<SourceFindings> FindAsync(UserAccess user, SearchRequest request, QueryPlan plan, CancellationToken cancel = default) =>
        FindAsync(user, request with
        {
            Question = plan.Question, MoreSearches = plan.MoreSearches, Categories = plan.Documents, Product = request.Product ?? plan.Product,
        }, cancel);

    /// <summary>Only with the filters that the user set.</summary>
    public async Task<SourceFindings> FindAsync(UserAccess user, SearchRequest request, CancellationToken cancel = default)
    {
        var found = await search.SearchAsync(user, request, cancel);
        return new SourceFindings(found, $"{found.Count} sources");
    }
}
