using Rag.Core.Access;
using Rag.Core.Routing;
using Rag.Core.Search;

namespace Rag.Core.Federation;

/// <summary>One place to look: documents, the customer database or the internet. A new source only has to implement this.</summary>
public interface IKnowledgeSource
{
    /// <summary>Its name in the list of steps.</summary>
    string Step { get; }

    /// <summary>One sentence for the user if this source can't be reached.</summary>
    string MissingNote { get; }

    bool IsChosen(QueryPlan plan);

    /// <summary>Checks again whether this user may use it, and searches.</summary>
    Task<SourceFindings> FindAsync(UserAccess user, SearchRequest request, QueryPlan plan, CancellationToken cancel = default);
}
