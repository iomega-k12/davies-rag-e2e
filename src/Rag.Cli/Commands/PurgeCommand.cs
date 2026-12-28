using Qdrant.Client;
using Rag.Core.Configuration;
using Rag.Core.Storage;

namespace Rag.Cli.Commands;

/// <summary>Deletes hidden chunks for good. Without --yes it only counts them.</summary>
internal static class PurgeCommand
{
    public static async Task<int> RunAsync(FolderRules rules, QdrantClient qdrant, bool confirmed)
    {
        await qdrant.HealthAsync();
        var store = new ChunkStore(qdrant);
        var hidden = await store.CountHiddenAsync(rules.Collections);

        if (hidden == 0)
        {
            Console.WriteLine("There are no hidden chunks.");
        }
        else if (!confirmed)
        {
            Console.WriteLine($"{hidden} hidden chunks. To delete them for good, run: purge --yes");
        }
        else
        {
            await store.PurgeHiddenAsync(rules.Collections);
            Console.WriteLine($"Deleted {hidden} hidden chunks.");
        }
        return 0;
    }
}
