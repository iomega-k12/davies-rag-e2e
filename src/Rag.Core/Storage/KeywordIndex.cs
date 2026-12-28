using Qdrant.Client;
using Qdrant.Client.Grpc;

namespace Rag.Core.Storage;

/// <summary>The full-text index that keyword search needs. It is built from the chunk text that is already stored.</summary>
internal static class KeywordIndex
{
    public const string Field = "text";

    /// <summary>Adds the index, also to a collection that already holds chunks. Repeating it changes nothing.</summary>
    public static Task CreateAsync(QdrantClient qdrant, string collection) =>
        qdrant.CreatePayloadIndexAsync(collection, Field, PayloadSchemaType.Text, new PayloadIndexParams { TextIndexParams = Rules() });

    public static async Task<bool> ExistsAsync(QdrantClient qdrant, string collection) =>
        (await qdrant.GetCollectionInfoAsync(collection)).PayloadSchema.ContainsKey(Field);

    /// <summary>How text is turned into words. Qdrant treats the question the same way, so the two can match.</summary>
    internal static TextIndexParams Rules() => new()
    {
        Tokenizer = TokenizerType.Word,
        Lowercase = true,
        // "leaks" and "leaking" both become "leak".
        Stemmer = new StemmingAlgorithm { Snowball = new SnowballParams { Language = "english" } },
        // Words such as "the" and "is" are in every chunk, so they say nothing about it.
        Stopwords = new StopwordsSet { Languages = { "english" } },
        // Without this the index can only filter, not rank.
        Scoring = new TextScoringParams { Type = TextScoringType.Bm25 },
    };
}
