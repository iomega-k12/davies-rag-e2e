namespace Rag.Core.Embeddings;

/// <summary>Turns text into vectors. Tests replace it with a fake, so they need no Azure.</summary>
public interface IEmbedder
{
    Task<IReadOnlyList<float[]>> EmbedAsync(IReadOnlyList<string> texts, CancellationToken cancel = default);
}
