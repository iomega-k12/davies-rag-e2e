using Qdrant.Client;
using Qdrant.Client.Grpc;
using Rag.Core.Access;
using Rag.Core.Configuration;
using Rag.Core.Embeddings;
using Rag.Core.Storage;

namespace Rag.Core.Search;

/// <summary>Finds the chunks that best match a question, among those the user may see.</summary>
public sealed class SearchService(QdrantClient qdrant, Embedder embedder, FolderRules rules) : IDocumentSearch
{
    /// <summary>Weaker semantic matches are left out. Without this, even an unrelated question returns the closest chunks.</summary>
    /// <remarks>
    /// Only valid for this embedding model. Checked with the 35 test questions of the evaluate command.
    /// Keyword search doesn't need it: a chunk that shares no word with the question is never returned.
    /// </remarks>
    public const float MinimumScore = 0.25f;

    /// <summary>How many matches each method contributes to a hybrid search.</summary>
    private const int Candidates = 20;

    /// <summary>The caller says who is asking, not where to search. There is no way to search without a user.</summary>
    public async Task<IReadOnlyList<SearchResult>> SearchAsync(UserAccess user, SearchRequest request, CancellationToken cancel = default)
    {
        // A category the user may not see looks the same as one that doesn't exist.
        var folders = AccessRules.AllowedFolders(user, rules)
            .Where(folder => request.Category is null || folder.Category == request.Category)
            .Where(folder => request.Categories is null || request.Categories.Contains(folder.Category))
            .ToList();
        if (folders.Count == 0)
            return [];

        var collections = await FindCollectionsAsync(folders, needsKeywords: request.Mode != SearchMode.Semantic, cancel);
        var filter = BuildFilter(user, request);
        var limit = request.Mode == SearchMode.Hybrid ? Math.Max(Candidates, request.Limit) : request.Limit;

        string[] texts = [request.Question, .. request.MoreSearches ?? []];

        // One list for each text and method, all at the same time.
        var searches = new List<Task<IReadOnlyList<ScoredPoint>>>();
        if (request.Mode != SearchMode.Keyword)
        {
            foreach (var vector in await embedder.EmbedAsync(texts, cancel))
                searches.Add(SearchAllAsync(collections, limit, collection => SemanticQuery(collection, vector, filter, limit), cancel));
        }
        if (request.Mode != SearchMode.Semantic)
        {
            foreach (var text in texts)
                searches.Add(SearchAllAsync(collections, limit, collection => KeywordQuery(collection, text, filter, limit), cancel));
        }
        var lists = await Task.WhenAll(searches);

        var ranked = lists is [var only]
            ? only.Select(match => (Item: match, match.Score))
            // The user's own words count double, so that the added versions can't push out what they found.
            : RankFusion.Merge(match => match.Id, [.. lists, .. lists.Where((_, index) => index % texts.Length == 0)]);
        return [.. ranked.Take(request.Limit).Select(match => ToResult(match.Item, match.Score))];
    }

    /// <summary>The access rules, plus the filters the user asked for. All of them must match, so a filter can't add results.</summary>
    internal static Filter BuildFilter(UserAccess user, SearchRequest request)
    {
        var filter = AccessRules.RequiredFilter(user);
        if (request.Product is not null)
            filter.Must.Add(Conditions.MatchKeyword("product_type", request.Product));
        if (request.Category is not null)
            filter.Must.Add(Conditions.MatchKeyword("category", request.Category));
        return filter;
    }

    internal static QueryPoints SemanticQuery(string collection, float[] vector, Filter filter, int limit) => new()
    {
        CollectionName = collection,
        Query = vector,
        ScoreThreshold = MinimumScore,
        Filter = filter,
        Limit = (ulong)limit,
        WithPayload = true,
    };

    internal static QueryPoints KeywordQuery(string collection, string question, Filter filter, int limit) => new()
    {
        CollectionName = collection,
        Query = new TextQuery { Query = question },
        Using = KeywordIndex.Field,
        Filter = filter,
        Limit = (ulong)limit,
        WithPayload = true,
    };

    /// <summary>Asks every collection at the same time and keeps the best matches overall.</summary>
    /// <remarks>
    /// Semantic scores can be compared across collections. BM25 scores only roughly,
    /// because how rare a word is gets counted in each collection separately.
    /// </remarks>
    private async Task<IReadOnlyList<ScoredPoint>> SearchAllAsync(
        IReadOnlyList<string> collections, int limit, Func<string, QueryPoints> query, CancellationToken cancel)
    {
        var lists = await Task.WhenAll(collections.Select(collection => qdrant.QueryAsync(query(collection), cancel)));
        return [.. lists.SelectMany(matches => matches).OrderByDescending(match => match.Score).Take(limit)];
    }

    /// <summary>Skips collections that hold nothing yet.</summary>
    private async Task<IReadOnlyList<string>> FindCollectionsAsync(IEnumerable<FolderRule> folders, bool needsKeywords, CancellationToken cancel)
    {
        var found = new List<string>();
        foreach (var collection in folders.Select(folder => folder.Collection).Distinct())
        {
            if (!await qdrant.CollectionExistsAsync(collection, cancel))
                continue;
            if (needsKeywords && !await KeywordIndex.ExistsAsync(qdrant, collection))
                throw new RagException("The keyword index is missing. Run ingest to add it.");
            found.Add(collection);
        }
        return found.Count > 0 ? found : throw new RagException("Nothing is stored yet. Run ingest first.");
    }

    private static SearchResult ToResult(ScoredPoint match, float score) => new(
        score,
        match.Payload["title"].StringValue,
        (int)match.Payload["page"].IntegerValue,
        match.Payload["section"].StringValue,
        match.Payload["text"].StringValue,
        match.Payload["chunk_strategy"].StringValue,
        match.Payload["source_file"].StringValue,
        match.Payload["region"].StringValue);
}
