using Rag.Core.Configuration;

namespace Rag.Core.Evaluation;

/// <param name="Stored">Asked first, so its answer is in the cache.</param>
public sealed record QuestionPair(string Stored, string Asked);

/// <summary>The examples in data\evaluation\cache-pairs.json.</summary>
/// <param name="Same">The same question in other words. The stored answer should be found.</param>
/// <param name="Different">Nearly the same words, but another answer. Nothing may be found.</param>
public sealed record CachePairs(QuestionPair[] Same, QuestionPair[] Different)
{
    public static CachePairs Load(string path) => JsonFile.Read<CachePairs>(path);
}
