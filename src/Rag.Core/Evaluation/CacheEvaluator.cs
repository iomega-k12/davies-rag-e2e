using System.Diagnostics;
using Rag.Core.Answering;
using Rag.Core.Caching;
using Rag.Core.Embeddings;

namespace Rag.Core.Evaluation;

/// <summary>Stores all first questions of the pairs, then asks the second ones. So each one competes with all others, as in real use.</summary>
public sealed class CacheEvaluator(AnswerCache cache, IEmbedder embedder, CachePairs pairs)
{
    /// <summary>Few enough not to exceed Azure's limit on requests.</summary>
    private const int ParallelCalls = 6;

    /// <summary>A scope that no user has, and a new one for each run.</summary>
    private readonly CacheKey _key = new("evaluation", "none", null, null, "", "", Guid.NewGuid().ToString());

    public async Task<CacheReport> RunAsync()
    {
        string[] stored = [.. pairs.Same.Concat(pairs.Different).Select(pair => pair.Stored).Distinct()];
        var vectors = await embedder.EmbedAsync(stored);
        foreach (var (question, vector) in stored.Zip(vectors))
            await cache.StoreAsync(new CacheSlot(_key, question, vector), new Answer(true, question, []));

        var known = stored.Zip(vectors).ToDictionary(item => item.First, item => item.Second);
        return new CacheReport(await AskAsync(pairs.Same, known), await AskAsync(pairs.Different, known));
    }

    private async Task<CheckedPair[]> AskAsync(QuestionPair[] all, Dictionary<string, float[]> known)
    {
        var results = new CheckedPair[all.Length];
        await Parallel.ForEachAsync(all.Index(), new ParallelOptions { MaxDegreeOfParallelism = ParallelCalls }, async (item, cancel) =>
        {
            var clock = Stopwatch.StartNew();
            var lookup = await cache.FindSimilarAsync(new CacheSlot(_key, item.Item.Asked), cancel);
            if (lookup.Slot?.Vector is not { } vector)
                throw new RagException("The cache or Azure failed during the measurement. Please run it again.");

            // The answer is the stored question itself, so it shows which one was found.
            results[item.Index] = new CheckedPair(item.Item, Similarity(vector, known[item.Item.Stored]), lookup.Answer?.Text, clock.Elapsed);
        });
        return results;
    }

    /// <summary>The vectors of this model all have length 1, so this is the cosine similarity.</summary>
    private static double Similarity(float[] first, float[] second) => first.Zip(second, (a, b) => (double)a * b).Sum();
}
