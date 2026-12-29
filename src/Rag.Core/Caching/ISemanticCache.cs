using Rag.Core.Answering;

namespace Rag.Core.Caching;

/// <summary>Stores answers and finds them by question. It doesn't decide whether an answer fits: that is the job of <see cref="AnswerCache"/>.</summary>
public interface ISemanticCache
{
    /// <summary>Only finds exactly the same text.</summary>
    Task<CachedAnswer?> FindSameAsync(CacheSlot slot, CancellationToken cancel = default);

    /// <summary>The questions with the closest meaning and the same key, best first.</summary>
    Task<IReadOnlyList<CachedAnswer>> FindSimilarAsync(CacheSlot slot, int count, CancellationToken cancel = default);

    Task StoreAsync(CacheSlot slot, Answer answer, CancellationToken cancel = default);
}
