using Rag.Core.Access;

namespace Rag.Core.Storage;

/// <summary>Says which state the documents of a user are in. Tests replace it with a fake, so they need no Qdrant.</summary>
public interface IDocumentVersion
{
    /// <returns>A short code that changes with every document that this user may see.</returns>
    Task<string> GetAsync(UserAccess user, CancellationToken cancel = default);
}
