using Qdrant.Client;
using Rag.Core.Answering;
using Rag.Core.Caching;
using Rag.Core.Configuration;
using Rag.Core.Embeddings;
using Rag.Core.Evaluation;
using Rag.Core.Models;

namespace Rag.Cli.Commands;

/// <summary>Measures which questions the cache treats as equal.</summary>
internal static class EvaluateCacheCommand
{
    /// <summary>The questions of the measurement delete themselves soon.</summary>
    private static readonly TimeSpan Lifetime = TimeSpan.FromMinutes(5);

    public static async Task<int> RunAsync(ProjectPaths paths, Settings settings, FolderRules rules, QdrantClient qdrant)
    {
        var pairs = CachePairs.Load(paths.CachePairs);
        await using var redis = await RedisSemanticCache.ConnectAsync(settings, Lifetime);
        await redis.CountAsync();   // a clear message if Redis is down

        var cache = AnswerPipelineFactory.CreateCache(settings, rules, qdrant, ChatClientFactory.Create(settings), redis);
        var report = await new CacheEvaluator(cache, new Embedder(settings), pairs).RunAsync();

        Console.WriteLine("Same meaning, not found");
        foreach (var pair in report.Same.Where(pair => pair.Found is null).Select(Describe).DefaultIfEmpty("  None"))
            Console.WriteLine(pair);

        Console.WriteLine("\nWrong matches");
        foreach (var pair in report.Wrong.Select(pair => $"{Describe(pair)}\n        Found: {pair.Found}").DefaultIfEmpty("  None"))
            Console.WriteLine(pair);

        var times = report.Same.Concat(report.Different).Select(pair => pair.Time.TotalSeconds).Order().ToList();
        Console.WriteLine("\nTargets");
        Console.WriteLine($"  {(report.MeetsSafety ? "Met" : "MISSED"),-8}Safety:   {report.Wrong.Count} wrong matches among {report.Different.Count} nearly equal and {report.Same.Count} equal pairs (target 0)");
        Console.WriteLine($"  {"",-8}Found:    {report.Found} of {report.Same.Count} questions in other words");
        Console.WriteLine($"  {"",-8}Lookup:   half within {times[times.Count / 2]:0.0} s, 95% within {times[(int)(times.Count * 0.95)]:0.0} s");

        Console.WriteLine("\nWhy a similarity limit isn't enough");
        Console.WriteLine($"  Same meaning, least similar:       {report.Same.Min(pair => pair.Similarity):0.00}");
        Console.WriteLine($"  Different meaning, most similar:   {report.Different.Max(pair => pair.Similarity):0.00}");
        return report.MeetsSafety ? 0 : 1;
    }

    private static string Describe(CheckedPair pair) => $"  {pair.Similarity:0.00}  {pair.Pair.Stored} | {pair.Pair.Asked}";
}
