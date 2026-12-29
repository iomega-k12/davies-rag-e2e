using System.Collections.Concurrent;

namespace Rag.Api.Chats;

/// <summary>Lets each chat answer one message at a time. Two at once would overwrite each other's session.</summary>
/// <remarks>It works inside one process. Several copies of the API would need a lock in the database.</remarks>
internal sealed class ChatLocks
{
    private readonly ConcurrentDictionary<Guid, bool> _busy = new();

    /// <returns>Null if the chat is busy. Otherwise dispose it to free the chat.</returns>
    public IDisposable? TryEnter(Guid chatId) => _busy.TryAdd(chatId, true) ? new Entry(this, chatId) : null;

    private sealed class Entry(ChatLocks locks, Guid chatId) : IDisposable
    {
        public void Dispose() => locks._busy.TryRemove(chatId, out _);
    }
}
