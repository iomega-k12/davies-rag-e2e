using Rag.Core.Search;

namespace Rag.Core.Answering;

/// <summary>A chunk given to the model.</summary>
/// <param name="Number">What the answer cites, like [1].</param>
public sealed record Source(int Number, SearchResult Chunk);
