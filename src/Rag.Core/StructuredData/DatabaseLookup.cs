using Rag.Core.Search;

namespace Rag.Core.StructuredData;

/// <param name="Rows">The result as a source, only if the outcome is Found.</param>
/// <param name="Detail">For the steps. It can contain a name from the question, but never a row.</param>
public sealed record DatabaseLookup(DatabaseOutcome Outcome, SearchResult? Rows, string Detail);
