using System.ClientModel;
using OpenAI.Embeddings;
using Rag.Core.Configuration;
using Rag.Core.Models;

namespace Rag.Core.Embeddings;

/// <summary>Turns text into vectors. Chunks and questions must use the same model, or their vectors can't be compared.</summary>
public sealed class Embedder(Settings settings) : IEmbedder
{
    private readonly EmbeddingClient _client = new(
        settings.EmbeddingDeployment,
        new ApiKeyCredential(settings.ApiKey),
        AzureClientOptions.Create(settings));

    public async Task<IReadOnlyList<float[]>> EmbedAsync(IReadOnlyList<string> texts, CancellationToken cancel = default)
    {
        OpenAIEmbeddingCollection result = await _client.GenerateEmbeddingsAsync(texts, cancellationToken: cancel);
        return [.. result.Select(embedding => embedding.ToFloats().ToArray())];
    }
}
