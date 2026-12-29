using Rag.Core.Search;
using Rag.Core.StructuredData;

namespace Rag.Core.Routing;

/// <summary>Everything that was found for a question.</summary>
/// <param name="Question">Complete without the chat before it.</param>
/// <param name="Documents">Best first.</param>
/// <param name="Database">Null if the customer database wasn't asked, or couldn't be used.</param>
public sealed record FoundSources(string Question, IReadOnlyList<SearchResult> Documents, DatabaseLookup? Database = null);
