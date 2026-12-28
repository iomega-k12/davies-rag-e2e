using Qdrant.Client;
using Rag.Core.Configuration;
using Rag.Core.Embeddings;
using Rag.Core.Parsing;
using Rag.Core.Pipeline;
using Rag.Core.Storage;

namespace Rag.Cli.Commands;

/// <summary>Reads the PDFs and stores their chunks.</summary>
internal static class IngestCommand
{
    public static async Task<int> RunAsync(ProjectPaths paths, Settings settings, FolderRules rules, QdrantClient qdrant)
    {
        await qdrant.HealthAsync();
        var pipeline = new IngestPipeline(rules, new OcrReader(paths.OcrLanguages), new Embedder(settings), new ChunkStore(qdrant));
        var results = await pipeline.RunAsync(paths.Data);

        foreach (var result in results)
        {
            Console.WriteLine(result.Error is null
                ? $"Stored  {result.SourceFile}: {result.Pages} pages, {result.Chunks} chunks{(result.UsedOcr ? ", read with OCR" : "")}"
                : $"Skipped {result.SourceFile}: {result.Error}");
            if (result.UnreadPages.Count > 0)
                Console.WriteLine($"        Not read, only an image: page {string.Join(", ", result.UnreadPages)}");
        }

        var skipped = results.Count(result => result.Error is not null);
        Console.WriteLine($"Done: {results.Count - skipped} stored, {skipped} skipped");
        return skipped == 0 ? 0 : 1;
    }
}
