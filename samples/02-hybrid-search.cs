#:project ../src/Rag.Core/Rag.Core.csproj
#:property PublishAot=false

// Slice 2: one question, three ways to search. Qdrant does all the ranking and merging.
//   Which list would have helped the customer most?
//
// Run "ingest" first, because this reads the chunks it stored.
// Run:               dotnet run samples\02-hybrid-search.cs
// Another question:  dotnet run samples\02-hybrid-search.cs -- "What does HO-120 cover?"

using System.ClientModel;
using Grpc.Core;
using Qdrant.Client;
using Qdrant.Client.Grpc;
using Rag.Core;
using Rag.Core.Configuration;
using Rag.Core.Embeddings;

const string Collection = "us_policies";
const string TextField = "text";
const float MinimumScore = 0.25f;

try
{
    var question = args.Length > 0 ? string.Join(' ', args) : "My toilet overflowed because the sewer backed up";
    var settings = Settings.Load(ProjectPaths.Find().EnvFile);
    using var qdrant = new QdrantClient(settings.QdrantHost, settings.QdrantPort);

    var vector = (await new Embedder(settings).EmbedAsync([question]))[0];
    var words = new TextQuery { Query = question };
    var activeOnly = new Filter { Must = { Conditions.Match("is_active", true) } };

    Console.WriteLine($"Question: {question}");

    // 1. By meaning: which chunk vectors are closest to the question's vector?
    Show("Semantic", await qdrant.QueryAsync(
        Collection, query: vector, filter: activeOnly, scoreThreshold: MinimumScore, limit: 3));

    // 2. By words: which chunks share words with the question? Rare words count more.
    Show("Keyword", await qdrant.QueryAsync(
        Collection, query: words, usingVector: TextField, filter: activeOnly, limit: 3));

    // 3. Both: Qdrant runs the two searches in "prefetch", then merges them by position.
    //    A chunk that is high in both lists wins. The scores themselves are ignored.
    Show("Hybrid", await qdrant.QueryAsync(
        Collection,
        prefetch:
        [
            new PrefetchQuery { Query = vector, Filter = activeOnly, ScoreThreshold = MinimumScore, Limit = 20 },
            new PrefetchQuery { Query = words, Using = TextField, Filter = activeOnly, Limit = 20 },
        ],
        query: new Rrf { K = 60 },
        filter: activeOnly,
        limit: 3));
    return 0;
}
catch (RagException ex)
{
    Console.Error.WriteLine($"\nStopped: {ex.Message}");
    return 1;
}
catch (RpcException ex)
{
    Console.Error.WriteLine(ex.StatusCode is StatusCode.Unavailable
        ? "\nStopped: Can't reach Qdrant. Start it with: docker compose up -d"
        : "\nStopped: Qdrant can't run this search. Run ingest first.");
    return 1;
}
catch (ClientResultException ex)
{
    Console.Error.WriteLine($"\nStopped: Azure returned an error ({ex.Status}). Check the values in .env.");
    return 1;
}

static void Show(string name, IReadOnlyList<ScoredPoint> matches)
{
    Console.WriteLine($"\n===== {name} =====");
    foreach (var match in matches)
        Console.WriteLine($"  {match.Score:0.0000} | page {match.Payload["page"].IntegerValue} | {match.Payload["section"].StringValue}");
    if (matches.Count == 0)
        Console.WriteLine("  No relevant results");
}
