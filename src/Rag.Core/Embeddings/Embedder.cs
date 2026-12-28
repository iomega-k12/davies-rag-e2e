using System.ClientModel;
using OpenAI;
using OpenAI.Embeddings;
using Rag.Core.Configuration;

namespace Rag.Core.Embeddings;

/// <summary>Turns text into vectors. Chunks and questions must use the same model, or their vectors can't be compared.</summary>
public sealed class Embedder(Settings settings)
{
    private readonly EmbeddingClient _client = new(
        settings.EmbeddingDeployment,
        new ApiKeyCredential(settings.ApiKey),
        new OpenAIClientOptions { Endpoint = settings.Endpoint });

    public async Task<IReadOnlyList<float[]>> EmbedAsync(IReadOnlyList<string> texts)
    {
        OpenAIEmbeddingCollection result = await _client.GenerateEmbeddingsAsync(texts);
        return [.. result.Select(embedding => embedding.ToFloats().ToArray())];
    }
}
