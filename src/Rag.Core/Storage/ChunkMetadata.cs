using Qdrant.Client.Grpc;
using Rag.Core.Chunking;
using Rag.Core.Configuration;
using Rag.Core.Pipeline;

namespace Rag.Core.Storage;

/// <summary>The 17 fields stored with each chunk.</summary>
public sealed record ChunkMetadata
{
    // Source
    public required string DocumentId { get; init; }
    public required string Title { get; init; }
    public required string SourceFile { get; init; }
    public required int Page { get; init; }
    public required string Section { get; init; }

    // Product. Empty for documents without a product, such as financial reports.
    public required string ProductType { get; init; }
    public required string ProductCode { get; init; }

    // Access
    public required string Category { get; init; }
    public required string Region { get; init; }
    public required string[] AllowedRoles { get; init; }

    // Version
    public required string FileHash { get; init; }
    public required int Version { get; init; }
    public required bool IsActive { get; init; }
    public required DateTimeOffset IngestedAt { get; init; }

    // Chunk
    public required string ChunkStrategy { get; init; }
    public required int ChunkIndex { get; init; }
    public required string Text { get; init; }

    /// <summary>Access values come only from the folder's rule, never from the file beside the PDF.</summary>
    public static ChunkMetadata Create(
        Chunk chunk, string strategy, string sourceFile, string fileHash, DateTimeOffset ingestedAt, DocumentInfo info, FolderRule rule) => new()
    {
        DocumentId = Path.GetFileNameWithoutExtension(sourceFile),
        Title = info.Title,
        SourceFile = sourceFile,
        Page = chunk.Page,
        Section = chunk.Section,
        ProductType = info.ProductType ?? "",
        ProductCode = info.ProductCode ?? "",
        Category = rule.Category,
        Region = rule.Region,
        AllowedRoles = rule.AllowedRoles,
        FileHash = fileHash,
        Version = 1, // Old versions are kept from slice 6 on.
        IsActive = true,
        IngestedAt = ingestedAt,
        ChunkStrategy = strategy,
        ChunkIndex = chunk.Index,
        Text = chunk.Text,
    };

    public Dictionary<string, Value> ToPayload() => new()
    {
        ["document_id"] = DocumentId,
        ["title"] = Title,
        ["source_file"] = SourceFile,
        ["page"] = Page,
        ["section"] = Section,
        ["product_type"] = ProductType,
        ["product_code"] = ProductCode,
        ["category"] = Category,
        ["region"] = Region,
        ["allowed_roles"] = AllowedRoles,
        ["file_hash"] = FileHash,
        ["version"] = Version,
        ["is_active"] = IsActive,
        ["ingested_at"] = IngestedAt.ToString("O"),
        ["chunk_strategy"] = ChunkStrategy,
        ["chunk_index"] = ChunkIndex,
        ["text"] = Text,
    };
}
