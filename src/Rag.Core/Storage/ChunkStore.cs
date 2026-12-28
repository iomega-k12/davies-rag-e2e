using System.Security.Cryptography;
using System.Text;
using Qdrant.Client;
using Qdrant.Client.Grpc;

namespace Rag.Core.Storage;

/// <summary>Writes chunks to Qdrant. Searching is only possible through SearchService, which applies the filters.</summary>
public sealed class ChunkStore(QdrantClient qdrant)
{
    /// <summary>Replaces everything stored for one document, so a second run leaves no duplicates.</summary>
    public async Task ReplaceDocumentAsync(
        string collection, string documentId, IReadOnlyList<ChunkMetadata> chunks, IReadOnlyList<float[]> vectors)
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

        var points = chunks.Zip(vectors, (chunk, vector) => new PointStruct
        {
            Id = PointId(chunk),
            Vectors = vector,
            Payload = { chunk.ToPayload() },
        }).ToList();

        await qdrant.DeleteAsync(collection, Conditions.MatchKeyword("document_id", documentId));
        await qdrant.UpsertAsync(collection, points);
    }

    /// <summary>The same chunk always gets the same ID.</summary>
    private static Guid PointId(ChunkMetadata chunk) => new(
        SHA256.HashData(Encoding.UTF8.GetBytes($"{chunk.DocumentId}|{chunk.Version}|{chunk.ChunkIndex}")).AsSpan(0, 16));
}
