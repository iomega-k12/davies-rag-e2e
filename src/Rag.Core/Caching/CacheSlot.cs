namespace Rag.Core.Caching;

/// <summary>Where the answer to a question belongs in the cache.</summary>
/// <param name="Question">Complete without the chat before it.</param>
/// <param name="Vector">The meaning of the question. Null until it was needed.</param>
public sealed record CacheSlot(CacheKey Key, string Question, float[]? Vector = null);
