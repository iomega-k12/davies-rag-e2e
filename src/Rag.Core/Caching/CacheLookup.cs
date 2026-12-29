using Rag.Core.Answering;

namespace Rag.Core.Caching;

/// <param name="Slot">Where to store the new answer. Null if the cache can't be used.</param>
/// <param name="Answer">Null if nothing fits.</param>
/// <param name="Detail">For the list of steps. It never contains a question.</param>
public sealed record CacheLookup(CacheSlot? Slot, Answer? Answer, string Detail)
{
    public static CacheLookup Unavailable { get; } = new(null, null, "not available, so not used");
}
