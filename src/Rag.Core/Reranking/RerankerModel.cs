using System.Security.Cryptography;

namespace Rag.Core.Reranking;

/// <summary>Finds the model files and makes sure that nobody changed them. Another model could change every answer.</summary>
/// <param name="Weights">The model in the ONNX format.</param>
/// <param name="Vocabulary">The word pieces that the model knows.</param>
/// <remarks>From cross-encoder/ms-marco-MiniLM-L6-v2 on Hugging Face, revision 233902d2, Apache 2.0.</remarks>
public sealed record RerankerModel(string Weights, string Vocabulary)
{
    private const string WeightsHash = "c80a8b34256ea453093d612e3ac48d3d965a0c0a48c7906709af8b8e28461bf9";
    private const string VocabularyHash = "07eced375cec144d27c900241f3e339478dec958f92fddbc551f295c992038a3";

    public static RerankerModel Load(string folder) =>
        new(Check(Path.Combine(folder, "model.onnx"), WeightsHash), Check(Path.Combine(folder, "vocab.txt"), VocabularyHash));

    internal static string Check(string path, string hash)
    {
        if (!File.Exists(path))
            throw new RagException($"The reranker file is missing: {path}\nGet it back with Git, or use --no-rerank.");

        using var file = File.OpenRead(path);
        return Convert.ToHexStringLower(SHA256.HashData(file)) == hash
            ? path
            : throw new RagException($"The reranker file has changed and isn't used: {path}\nGet the original back with Git.");
    }
}
