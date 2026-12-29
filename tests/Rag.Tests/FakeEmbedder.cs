using Rag.Core.Embeddings;

namespace Rag.Tests;

/// <summary>Stands in for Azure. The vectors mean nothing: the fake cache doesn't compare them.</summary>
internal sealed class FakeEmbedder : IEmbedder
{
    public Task<IReadOnlyList<float[]>> EmbedAsync(IReadOnlyList<string> texts, CancellationToken cancel = default) =>
        Task.FromResult<IReadOnlyList<float[]>>([.. texts.Select(_ => new float[] { 1 })]);
}
