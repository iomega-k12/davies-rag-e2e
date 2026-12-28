using System.Security.Cryptography;
using System.Text;
using Qdrant.Client;
using Qdrant.Client.Grpc;

namespace Rag.Core.Storage;

/// <summary>Writes chunks to Qdrant. Searching is only possible through SearchService, which applies the filters.</summary>
public sealed class ChunkStore(QdrantClient qdrant)
{
    private static readonly Filter Hidden = new() { Must = { Conditions.Match("is_active", false) } };

    /// <summary>Lists every stored version of every document, without reading the text or the vectors.</summary>
    public async Task<IReadOnlyList<StoredVersion>> GetVersionsAsync(IEnumerable<string> collections)
    {
        var fields = new WithPayloadSelector
        {
            Include = new PayloadIncludeSelector
            {
                Fields =
                {
                    "source_file", "version", "is_active", "file_hash", "title",
                    "product_type", "product_code", "category", "region", "allowed_roles",
                },
            },
        };

        var chunks = new List<StoredVersion>();
        foreach (var collection in await ExistingAsync(collections))
        {
            PointId? next = null;
            do
            {
                var page = await qdrant.ScrollAsync(collection, limit: 1000, offset: next, payloadSelector: fields);
                chunks.AddRange(page.Result.Select(point => ToVersion(collection, point.Payload)));
                next = page.NextPageOffset;
            }
            while (next is not null);
        }

        return [.. chunks
            .GroupBy(chunk => chunk with { IsActive = true })
            .Select(version => version.Key with { IsActive = version.Any(chunk => chunk.IsActive) })];
    }

    /// <summary>Stores one version of a document. Other versions stay as they are.</summary>
    public async Task AddAsync(string collection, IReadOnlyList<ChunkMetadata> chunks, IReadOnlyList<float[]> vectors)
    {
        if (!await qdrant.CollectionExistsAsync(collection))
        {
            await qdrant.CreateCollectionAsync(collection, new VectorParams
            {
                Size = (ulong)vectors[0].Length,
                Distance = Distance.Cosine,
            });
        }

        await KeywordIndex.CreateAsync(qdrant, collection);
        await qdrant.UpsertAsync(collection, [.. chunks.Zip(vectors, (chunk, vector) => new PointStruct
        {
            Id = PointId(chunk),
            Vectors = vector,
            Payload = { chunk.ToPayload() },
        })]);
    }

    /// <summary>Makes one version of a document visible to search, and hides all its other versions.</summary>
    public async Task ShowOnlyAsync(string collection, string sourceFile, int version)
    {
        var isVersion = Conditions.Match("version", version);
        await SetActiveAsync(collection, true, new Filter { Must = { OfFile(sourceFile), isVersion } });
        await SetActiveAsync(collection, false, new Filter { Must = { OfFile(sourceFile) }, MustNot = { isVersion } });
    }

    /// <summary>Hides a document from search. Its chunks are kept until they are purged.</summary>
    public Task HideAsync(string collection, string sourceFile) =>
        SetActiveAsync(collection, false, new Filter { Must = { OfFile(sourceFile) } });

    public async Task<long> CountHiddenAsync(IEnumerable<string> collections)
    {
        var count = 0L;
        foreach (var collection in await ExistingAsync(collections))
            count += (long)await qdrant.CountAsync(collection, Hidden);
        return count;
    }

    /// <summary>Deletes the hidden chunks for good.</summary>
    public async Task PurgeHiddenAsync(IEnumerable<string> collections)
    {
        foreach (var collection in await ExistingAsync(collections))
            await qdrant.DeleteAsync(collection, Hidden);
    }

    private static Condition OfFile(string sourceFile) => Conditions.MatchKeyword("source_file", sourceFile);

    private Task SetActiveAsync(string collection, bool isActive, Filter filter) =>
        qdrant.SetPayloadAsync(collection, new Dictionary<string, Value> { ["is_active"] = isActive }, filter);

    private async Task<IReadOnlyList<string>> ExistingAsync(IEnumerable<string> collections)
    {
        var existing = await qdrant.ListCollectionsAsync();
        return [.. collections.Intersect(existing)];
    }

    private static StoredVersion ToVersion(string collection, IDictionary<string, Value> payload) => new(
        collection,
        payload["source_file"].StringValue,
        (int)payload["version"].IntegerValue,
        new Fingerprint(
            payload["file_hash"].StringValue,
            payload["title"].StringValue,
            payload["product_type"].StringValue,
            payload["product_code"].StringValue,
            payload["category"].StringValue,
            payload["region"].StringValue,
            Fingerprint.Join(payload["allowed_roles"].ListValue.Values.Select(role => role.StringValue))),
        payload["is_active"].BoolValue);

    /// <summary>The same chunk of the same version always gets the same ID, so storing it twice leaves no duplicate.</summary>
    private static Guid PointId(ChunkMetadata chunk) => new(
        SHA256.HashData(Encoding.UTF8.GetBytes($"{chunk.DocumentId}|{chunk.Version}|{chunk.ChunkIndex}")).AsSpan(0, 16));
}
