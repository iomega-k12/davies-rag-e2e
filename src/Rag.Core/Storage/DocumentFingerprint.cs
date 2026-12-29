using System.Security.Cryptography;
using System.Text;
using Qdrant.Client;
using Qdrant.Client.Grpc;
using Rag.Core.Access;
using Rag.Core.Configuration;

namespace Rag.Core.Storage;

/// <summary>One code for all documents that a user may see. An answer from the cache is only valid as long as it stays the same.</summary>
public sealed class DocumentFingerprint(QdrantClient qdrant, FolderRules rules) : IDocumentVersion
{
    /// <summary>Chunks are counted from 1.</summary>
    private const long FirstChunk = 1;

    private static readonly WithPayloadSelector Fields = new()
    {
        Include = new PayloadIncludeSelector { Fields = { "source_file", "version", "file_hash", "title", "product_type" } },
    };

    public async Task<string> GetAsync(UserAccess user, CancellationToken cancel = default)
    {
        var collections = AccessRules.AllowedFolders(user, rules).Select(folder => folder.Collection).Distinct();
        var lists = await Task.WhenAll(collections.Select(collection => ReadAsync(collection, user, cancel)));
        return Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(string.Join('\n', lists.SelectMany(list => list).Order(StringComparer.Ordinal)))));
    }

    /// <summary>Reads only the first chunk of each document. That is enough, because all its chunks have the same version.</summary>
    private async Task<IReadOnlyList<string>> ReadAsync(string collection, UserAccess user, CancellationToken cancel)
    {
        var filter = AccessRules.RequiredFilter(user);
        filter.Must.Add(Conditions.Match("chunk_index", FirstChunk));

        var documents = new List<string>();
        PointId? next = null;
        do
        {
            var page = await qdrant.ScrollAsync(collection, filter, limit: 1000, offset: next, payloadSelector: Fields, cancellationToken: cancel);
            documents.AddRange(page.Result.Select(chunk => Describe(collection, chunk)));
            next = page.NextPageOffset;
        }
        while (next is not null);
        return documents;
    }

    private static string Describe(string collection, RetrievedPoint chunk) => string.Join('|',
        [collection, .. chunk.Payload.OrderBy(field => field.Key, StringComparer.Ordinal).Select(field => field.Value.ToString())]);
}
