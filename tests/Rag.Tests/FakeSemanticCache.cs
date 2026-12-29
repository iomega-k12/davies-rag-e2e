using Rag.Core.Answering;
using Rag.Core.Caching;

namespace Rag.Tests;

/// <summary>Stands in for Redis. All questions of a scope count as very similar, so only the other checks can tell them apart.</summary>
internal sealed class FakeSemanticCache : ISemanticCache
{
    public List<(string Scope, CachedAnswer Entry)> Entries { get; } = [];

    /// <summary>Behaves as if Redis were down.</summary>
    public bool IsDown { get; set; }

    public double Similarity { get; set; } = 0.9;

    public Task<CachedAnswer?> FindSameAsync(CacheSlot slot, CancellationToken cancel = default) =>
        Run(() => InScope(slot).FirstOrDefault(entry => entry.Question == slot.Question));

    public Task<IReadOnlyList<CachedAnswer>> FindSimilarAsync(CacheSlot slot, int count, CancellationToken cancel = default) =>
        Run<IReadOnlyList<CachedAnswer>>(() => [.. InScope(slot).Take(count)]);

    public Task StoreAsync(CacheSlot slot, Answer answer, CancellationToken cancel = default) => Run(() =>
    {
        Entries.Add((slot.Key.Scope, new CachedAnswer(slot.Question, answer, DateTimeOffset.UtcNow, Similarity)));
        return true;
    });

    private IEnumerable<CachedAnswer> InScope(CacheSlot slot) => Entries.Where(entry => entry.Scope == slot.Key.Scope).Select(entry => entry.Entry);

    private Task<T> Run<T>(Func<T> action) => IsDown ? Task.FromException<T>(new TimeoutException()) : Task.FromResult(action());
}
