using Qdrant.Client;
using Rag.Core.Configuration;
using Rag.Core.Pipeline;

namespace Rag.Cli.Commands;

/// <summary>Brings the stored chunks up to date with the PDFs.</summary>
internal static class IngestCommand
{
    public static async Task<int> RunAsync(ProjectPaths paths, Settings settings, FolderRules rules, QdrantClient qdrant, bool force)
    {
        await qdrant.HealthAsync();
        var results = await IngestPipelineFactory.Create(paths, settings, rules, qdrant).RunAsync(paths.Data, force);

        foreach (var result in results)
        {
            Console.WriteLine($"{result.Status,-9} {result.SourceFile}{Describe(result)}");
            if (result.UnreadPages.Count > 0)
                Console.WriteLine($"          Not read, only an image: page {string.Join(", ", result.UnreadPages)}");
        }

        var counts = results.CountBy(result => result.Status).OrderBy(count => count.Key);
        Console.WriteLine($"Done: {string.Join(", ", counts.Select(count => $"{count.Value} {count.Key.ToString().ToLowerInvariant()}"))}");
        return results.Any(result => result.Status == IngestStatus.Failed) ? 1 : 0;
    }

    private static string Describe(IngestResult result) => result switch
    {
        { Error: not null } => $": {result.Error}",
        { Chunks: > 0 } => $": version {result.Version}, {result.Pages} pages, {result.Chunks} chunks{(result.UsedOcr ? ", read with OCR" : "")}",
        { Status: IngestStatus.Restored } => $": version {result.Version}",
        _ => "",
    };
}
