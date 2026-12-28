using System.ClientModel;
using System.Security.Cryptography;
using Grpc.Core;
using Rag.Core.Chunking;
using Rag.Core.Configuration;
using Rag.Core.Embeddings;
using Rag.Core.Parsing;
using Rag.Core.Storage;

namespace Rag.Core.Pipeline;

/// <summary>PDF -> text, tables or scanned pages -> chunks -> embeddings -> Qdrant. Unchanged PDFs are left alone.</summary>
public sealed class IngestPipeline(FolderRules rules, OcrReader ocr, Embedder embedder, ChunkStore store)
{
    /// <param name="force">Process every PDF again, for example after the code that splits them has changed.</param>
    /// <param name="stop">Stops the run between two PDFs. The next run continues where this one stopped.</param>
    public async Task<IReadOnlyList<IngestResult>> RunAsync(string dataFolder, bool force = false, CancellationToken stop = default)
    {
        var files = FindPdfs(dataFolder);
        var stored = (await store.GetVersionsAsync(rules.Collections)).ToLookup(version => (version.Collection, version.SourceFile));
        var expected = new HashSet<(string Collection, string SourceFile)>();

        var results = new List<IngestResult>();
        foreach (var (sourceFile, pdf) in files)
        {
            stop.ThrowIfCancellationRequested();
            try
            {
                var rule = rules.Get(Path.GetFileName(Path.GetDirectoryName(pdf)!));
                expected.Add((rule.Collection, sourceFile));
                results.Add(await IngestAsync(pdf, sourceFile, rule, [.. stored[(rule.Collection, sourceFile)]], force));
            }
            catch (Exception ex) when (!AffectsEveryFile(ex))
            {
                results.Add(new IngestResult(sourceFile, IngestStatus.Failed) { Error = ex.Message });
            }
        }

        // Deleted PDFs, and those whose folder is no longer listed in folders.json.
        foreach (var gone in stored.Where(versions => !expected.Contains(versions.Key) && versions.Any(version => version.IsActive)))
        {
            stop.ThrowIfCancellationRequested();
            await store.HideAsync(gone.Key.Collection, gone.Key.SourceFile);
            results.Add(new IngestResult(gone.Key.SourceFile, IngestStatus.Hidden));
        }
        return results;
    }

    /// <summary>The PDFs in the data folder, by their name in Qdrant, such as "us-policies/us-home.pdf".</summary>
    private static SortedDictionary<string, string> FindPdfs(string dataFolder)
    {
        var files = new SortedDictionary<string, string>(StringComparer.Ordinal);
        if (Directory.Exists(dataFolder))
        {
            foreach (var folder in Directory.GetDirectories(dataFolder))
            {
                foreach (var pdf in Directory.GetFiles(folder, "*.pdf"))
                    files.Add($"{Path.GetFileName(folder)}/{Path.GetFileName(pdf)}", pdf);
            }
        }

        // More likely a wrong or missing folder than a decision to delete everything.
        return files.Count > 0 ? files : throw new RagException($"No PDFs found in {dataFolder}. Nothing was changed.");
    }

    /// <summary>One bad file doesn't stop the run. A problem with Azure or Qdrant does, because it affects them all.</summary>
    private static bool AffectsEveryFile(Exception ex) =>
        ex is RpcException or ClientResultException or HttpRequestException or AggregateException or OperationCanceledException;

    private async Task<IngestResult> IngestAsync(
        string pdf, string sourceFile, FolderRule rule, IReadOnlyList<StoredVersion> stored, bool force)
    {
        var info = DocumentInfo.LoadFor(pdf);
        var hash = Convert.ToHexStringLower(SHA256.HashData(await File.ReadAllBytesAsync(pdf)));
        var plan = VersionPlan.Create(stored, Fingerprint.Create(hash, info, rule), force);

        var result = new IngestResult(sourceFile, plan.Status) { Version = plan.Version };
        if (plan.NeedsProcessing)
            result = await ProcessAsync(result, pdf, hash, info, rule);

        // The new version is stored by now, so the document never disappears in between.
        if (plan.ChangesVisibility)
            await store.ShowOnlyAsync(rule.Collection, sourceFile, plan.Version);
        return result;
    }

    private async Task<IngestResult> ProcessAsync(IngestResult result, string pdf, string hash, DocumentInfo info, FolderRule rule)
    {
        var document = PdfReader.Read(pdf);
        var chunks = document.IsScanned ? FixedSizeChunker.Split(ocr.Read(pdf), info.Title) : HeadingChunker.Split(document);
        if (chunks.Count == 0)
            throw new RagException("No text found, not even with OCR.");

        var now = DateTimeOffset.UtcNow;
        var metadata = chunks
            .Select(chunk => ChunkMetadata.Create(chunk, result.SourceFile, hash, result.Version, now, info, rule))
            .ToList();
        var vectors = await embedder.EmbedAsync([.. chunks.Select(chunk => chunk.EmbeddingText)]);
        await store.AddAsync(rule.Collection, metadata, vectors);

        return result with
        {
            Pages = document.PageCount,
            Chunks = chunks.Count,
            UsedOcr = document.IsScanned,
            UnreadPages = document.IsScanned ? [] : document.ImagePages,
        };
    }
}
