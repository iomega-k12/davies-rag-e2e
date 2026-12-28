using System.Security.Cryptography;
using Rag.Core.Chunking;
using Rag.Core.Configuration;
using Rag.Core.Embeddings;
using Rag.Core.Parsing;
using Rag.Core.Storage;
using UglyToad.PdfPig.Core;

namespace Rag.Core.Pipeline;

/// <param name="UsedOcr">True if the PDF was a scan, so its text may contain mistakes.</param>
/// <param name="UnreadPages">Pages that contain only an image, in a PDF where other pages have text.</param>
/// <param name="Error">Why the file was skipped, or null if it was stored.</param>
public sealed record IngestResult(string SourceFile, int Pages, int Chunks, bool UsedOcr, IReadOnlyList<int> UnreadPages, string? Error = null);

/// <summary>PDF -> text, tables or scanned pages -> chunks -> embeddings -> Qdrant.</summary>
public sealed class IngestPipeline(FolderRules rules, OcrReader ocr, Embedder embedder, ChunkStore store)
{
    public async Task<IReadOnlyList<IngestResult>> RunAsync(string dataFolder)
    {
        var results = new List<IngestResult>();
        foreach (var folder in Directory.GetDirectories(dataFolder).Order())
        {
            foreach (var pdf in Directory.GetFiles(folder, "*.pdf").Order())
            {
                var sourceFile = $"{Path.GetFileName(folder)}/{Path.GetFileName(pdf)}";
                try
                {
                    results.Add(await IngestAsync(pdf, sourceFile, rules.Get(Path.GetFileName(folder))));
                }
                catch (Exception ex) when (ex is RagException or PdfDocumentFormatException or IOException)
                {
                    // One bad file doesn't stop the run. A problem with Azure or Qdrant does, because it affects them all.
                    results.Add(new IngestResult(sourceFile, 0, 0, false, [], ex.Message));
                }
            }
        }
        return results;
    }

    private async Task<IngestResult> IngestAsync(string pdf, string sourceFile, FolderRule rule)
    {
        var info = DocumentInfo.LoadFor(pdf);
        var document = PdfReader.Read(pdf);
        var chunks = document.IsScanned ? FixedSizeChunker.Split(ocr.Read(pdf), info.Title) : HeadingChunker.Split(document);
        if (chunks.Count == 0)
            throw new RagException("No text found, not even with OCR.");

        var hash = Convert.ToHexStringLower(SHA256.HashData(await File.ReadAllBytesAsync(pdf)));
        var now = DateTimeOffset.UtcNow;
        var metadata = chunks
            .Select(chunk => ChunkMetadata.Create(chunk, sourceFile, hash, now, info, rule))
            .ToList();

        // Embed before replacing anything, so an Azure error leaves the stored chunks as they were.
        var vectors = await embedder.EmbedAsync([.. chunks.Select(chunk => chunk.EmbeddingText)]);
        await store.ReplaceDocumentAsync(rule.Collection, metadata[0].DocumentId, metadata, vectors);

        return new IngestResult(sourceFile, document.PageCount, chunks.Count, document.IsScanned, document.IsScanned ? [] : document.ImagePages);
    }
}
