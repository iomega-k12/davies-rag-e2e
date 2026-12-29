using Rag.Core.Caching;
using Rag.Core.Configuration;

namespace Rag.Cli.Commands;

/// <summary>Counts or deletes the stored answers. It never shows a question, because someone else may have asked it.</summary>
internal static class CacheCommand
{
    public static async Task<int> RunAsync(Settings settings, bool clear)
    {
        await using var cache = await RedisSemanticCache.ConnectAsync(settings);
        var groups = await cache.CountAsync();
        var total = groups.Values.Sum();

        if (clear)
        {
            await cache.ClearAsync();
            Console.WriteLine($"Deleted {total} answers.");
            return 0;
        }

        Console.WriteLine($"{total} answers. Each one is deleted after {RedisSemanticCache.DefaultLifetime.TotalHours:0} hours.");
        foreach (var (group, count) in groups.OrderBy(group => group.Key, StringComparer.Ordinal))
            Console.WriteLine($"  {count,4}  {group}");
        return 0;
    }
}
