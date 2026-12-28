using Rag.Core.Search;

namespace Rag.Core.Reranking;

/// <param name="Before">Its position in the search results, from 1.</param>
public sealed record RankedChunk(int Before, SearchResult Chunk);
