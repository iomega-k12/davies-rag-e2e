#:project ../src/Rag.Core/Rag.Core.csproj
#:property PublishAot=false

// Phase 3: the same search results, before and after reranking.
//   Which order would you rather give to a model that reads only the first few?
//
// Run "ingest" first, because this reads the chunks it stored. The reranker itself runs on this computer.
// Run:               dotnet run samples\08-reranking.cs
// Another question:  dotnet run samples\08-reranking.cs -- "Can I get travel cover for an illness I already have?"

using System.Diagnostics;
using Grpc.Core;
using Qdrant.Client;
using Rag.Core;
using Rag.Core.Access;
using Rag.Core.Configuration;
using Rag.Core.Embeddings;
using Rag.Core.Reranking;
using Rag.Core.Search;

try
{
    var question = args.Length > 0 ? string.Join(' ', args) : "What happens if I insure my belongings for too little?";
    var paths = ProjectPaths.Find();
    var settings = Settings.Load(paths.EnvFile);
    var rules = FolderRules.Load(Path.Combine(paths.Data, "..", "src", "Rag.Core", "Configuration", "folders.json"));
    using var qdrant = new QdrantClient(settings.QdrantHost, settings.QdrantPort);

    // 1. Fast: search compares numbers that were made earlier, and finds 20 candidates among all chunks.
    var user = new UserAccess("EU business user", "business_user", "EU");
    var found = await new SearchService(qdrant, new Embedder(settings), rules).SearchAsync(user, new SearchRequest(question, Limit: 20));

    // 2. Accurate: the cross-encoder reads the question and each candidate together.
    using var reranker = new CrossEncoderReranker(RerankerModel.Load(paths.RerankerModel));
    var clock = Stopwatch.StartNew();
    var ranked = reranker.Rerank(question, found);
    clock.Stop();

    Console.WriteLine($"Question: {question}\n\nBefore, as search found them");
    for (var i = 0; i < Math.Min(5, found.Count); i++)
        Console.WriteLine($"  {i + 1,2}. {Name(found[i])}");

    Console.WriteLine($"\nAfter reranking {found.Count} chunks in {clock.Elapsed.TotalSeconds:0.0} s. In brackets: the position before");
    for (var i = 0; i < Math.Min(5, ranked.Count); i++)
        Console.WriteLine($"  {i + 1,2}. {Name(ranked[i])}  ({1 + found.Index().First(chunk => chunk.Item.Text == ranked[i].Text).Index}), score {ranked[i].Score:0.0}");

    if (ranked.Count > 0)
        Console.WriteLine($"\nThe text that is first now:\n{ranked[0].Text}");
    return 0;

    static string Name(SearchResult chunk) => $"{chunk.Title}, page {chunk.Page}, {chunk.Section}";
}
catch (RagException ex)
{
    Console.Error.WriteLine($"\nStopped: {ex.Message}");
    return 1;
}
catch (RpcException)
{
    Console.Error.WriteLine("\nStopped: Can't use Qdrant. Start it with: docker compose up -d, then run ingest.");
    return 1;
}
