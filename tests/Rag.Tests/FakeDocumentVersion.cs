using Rag.Core.Access;
using Rag.Core.Storage;

namespace Rag.Tests;

/// <summary>Stands in for Qdrant. A test changes the version as "ingest" would.</summary>
internal sealed class FakeDocumentVersion : IDocumentVersion
{
    public string Version { get; set; } = "1";

    public Task<string> GetAsync(UserAccess user, CancellationToken cancel = default) => Task.FromResult(Version);
}
