using Rag.Core.Access;
using Rag.Core.Routing;
using Rag.Core.Search;
using Rag.Core.StructuredData;

namespace Rag.Core.Federation;

/// <summary>The customer database as a source. <see cref="StructuredDataSource"/> does the work, and checks the user.</summary>
public sealed class CustomerRecords(StructuredDataSource database) : IKnowledgeSource
{
    public string Step => "Database";

    public string MissingNote => "The customer database can't be reached at the moment, so that part is missing.";

    public bool IsChosen(QueryPlan plan) => plan.UsesDatabase;

    public async Task<SourceFindings> FindAsync(UserAccess user, SearchRequest request, QueryPlan plan, CancellationToken cancel = default)
    {
        var lookup = await database.FindAsync(user, plan.Question, cancel);
        return new SourceFindings(lookup.Rows is { } rows ? [rows] : [], lookup.Detail) { ChangeRefused = lookup.Outcome == DatabaseOutcome.ChangeRefused };
    }
}
