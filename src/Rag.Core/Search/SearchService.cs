using Qdrant.Client;
using Qdrant.Client.Grpc;
using Rag.Core.Embeddings;
using Rag.Core.Storage;

namespace Rag.Core.Search;

/// <summary>Finds the chunks that best match a question, by meaning, by words, or both.</summary>
public sealed class SearchService(QdrantClient qdrant, Embedder embedder)
{
    /// <summary>Weaker semantic matches are left out. Without this, even an unrelated question returns the closest chunks.</summary>
    /// <remarks>
    /// A starting value from a few questions, only valid for this embedding model. Slice 6 measures it properly.
    /// Keyword search doesn't need it: a chunk that shares no word with the question is never returned.
    /// </remarks>
    public const float MinimumScore = 0.25f;

    /// <summary>How many matches each method contributes to a hybrid search.</summary>
    internal const int Candidates = 20;

    /// <summary>The usual value for Reciprocal Rank Fusion. A low value would let the first few positions decide almost everything.</summary>
    internal const uint FusionK = 60;

    // There is no user and no access control yet. Both arrive in slice 3, before any restricted document does.
    public async Task<IReadOnlyList<SearchResult>> SearchAsync(
        string collection, string question, SearchMode mode = SearchMode.Hybrid, int limit = 5)
    {
        if (!await qdrant.CollectionExistsAsync(collection))
            throw new RagException("Nothing is stored yet. Run ingest first.");
        if (mode != SearchMode.Semantic && !await KeywordIndex.ExistsAsync(qdrant, collection))
            throw new RagException("The keyword index is missing. Run ingest to add it.");

        // Keyword search compares words, so it needs no embedding and no call to Azure.
        var vector = mode == SearchMode.Keyword ? [] : (await embedder.EmbedAsync([question]))[0];
        var matches = await qdrant.QueryAsync(BuildQuery(collection, question, vector, mode, limit));

        return [.. matches.Select(match => new SearchResult(
            match.Score,
            match.Payload["title"].StringValue,
            (int)match.Payload["page"].IntegerValue,
            match.Payload["section"].StringValue,
            match.Payload["text"].StringValue))];
    }

    internal static QueryPoints BuildQuery(string collection, string question, float[] vector, SearchMode mode, int limit)
    {
        var query = new QueryPoints
        {
            CollectionName = collection,
            Filter = RequiredFilter(),
            Limit = (ulong)limit,
            WithPayload = true,
        };

        switch (mode)
        {
            case SearchMode.Semantic:
                query.Query = vector;
                query.ScoreThreshold = MinimumScore;
                break;

            case SearchMode.Keyword:
                query.Query = new TextQuery { Query = question };
                query.Using = KeywordIndex.Field;
                break;

            case SearchMode.Hybrid:
                // Each list is filtered before the merge, because merged scores only reflect positions.
                query.Prefetch.Add(new PrefetchQuery
                {
                    Query = vector,
                    ScoreThreshold = MinimumScore,
                    Filter = RequiredFilter(),
                    Limit = Candidates,
                });
                query.Prefetch.Add(new PrefetchQuery
                {
                    Query = new TextQuery { Query = question },
                    Using = KeywordIndex.Field,
                    Filter = RequiredFilter(),
                    Limit = Candidates,
                });
                query.Query = new Rrf { K = FusionK };
                break;

            default:
                throw new ArgumentOutOfRangeException(nameof(mode));
        }
        return query;
    }

    /// <summary>Applied to every search. Callers have no way to change it or turn it off.</summary>
    internal static Filter RequiredFilter() => new()
    {
        Must = { Conditions.Match("is_active", true) },
    };
}
