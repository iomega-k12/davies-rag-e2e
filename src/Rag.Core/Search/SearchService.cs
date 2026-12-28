using Qdrant.Client;
using Qdrant.Client.Grpc;
using Rag.Core.Embeddings;

namespace Rag.Core.Search;

/// <summary>Finds the chunks closest in meaning to a question.</summary>
public sealed class SearchService(QdrantClient qdrant, Embedder embedder)
{
    /// <summary>Weaker matches are left out. Without this, even an unrelated question returns the closest chunks.</summary>
    /// <remarks>A starting value from a few questions, only valid for this embedding model. Slice 6 measures it properly.</remarks>
    public const float MinimumScore = 0.25f;

    // There is no user and no access control yet. Both arrive in slice 3, before any restricted document does.
    public async Task<IReadOnlyList<SearchResult>> SearchAsync(string collection, string question, int limit = 5)
    {
        if (!await qdrant.CollectionExistsAsync(collection))
            throw new RagException("Nothing is stored yet. Run ingest first.");

        var vector = (await embedder.EmbedAsync([question]))[0];
        var matches = await qdrant.QueryAsync(
            collection, query: vector, filter: RequiredFilter(), scoreThreshold: MinimumScore, limit: (ulong)limit);

        return [.. matches.Select(match => new SearchResult(
            match.Score,
            match.Payload["title"].StringValue,
            (int)match.Payload["page"].IntegerValue,
            match.Payload["section"].StringValue,
            match.Payload["text"].StringValue))];
    }

    /// <summary>Applied to every search. Callers have no way to change it or turn it off.</summary>
    internal static Filter RequiredFilter() => new()
    {
        Must = { Conditions.Match("is_active", true) },
    };
}
