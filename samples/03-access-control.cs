#:project ../src/Rag.Core/Rag.Core.csproj
#:property PublishAot=false

// Slice 3: two kinds of metadata filter.
//   Part 1, security:    access rules decide what a user may see. The safe way and the unsafe way.
//   Part 2, convenience: a product filter narrows the results, but never shows more.
//
// Run "ingest" first, because this reads the chunks it stored.
// Run:               dotnet run samples\03-access-control.cs
// Another question:  dotnet run samples\03-access-control.cs -- "What was the net profit?"
//                    (used in both parts)

using System.ClientModel;
using Grpc.Core;
using Qdrant.Client;
using Qdrant.Client.Grpc;
using Rag.Core;
using Rag.Core.Access;
using Rag.Core.Configuration;
using Rag.Core.Embeddings;
using Rag.Core.Search;

const int Limit = 5;

try
{
    var ownQuestion = args.Length > 0 ? string.Join(' ', args) : null;
    var question = ownQuestion ?? "Will home insurance prices go up?";
    var paths = ProjectPaths.Find();
    var settings = Settings.Load(paths.EnvFile);
    var rules = FolderRules.Load(Path.Combine(paths.Data, "..", "src", "Rag.Core", "Configuration", "folders.json"));
    var embedder = new Embedder(settings);
    using var qdrant = new QdrantClient(settings.QdrantHost, settings.QdrantPort);

    var usUser = new UserAccess("US business user", "business_user", "US");
    var executive = new UserAccess("Executive", "executive", UserAccess.AllRegions);
    var search = new SearchService(qdrant, embedder, rules);

    Console.WriteLine($"########## Part 1: access rules ##########\n\nQuestion: {question}\nUser:     {usUser.Name}");

    // SAFE: Qdrant never returns a chunk this user may not see, and still finds 5 others.
    var safe = await search.SearchAsync(usUser, new SearchRequest(question, SearchMode.Semantic, Limit: Limit));

    Console.WriteLine($"\n===== Safe: rules inside the search ({safe.Count} results) =====");
    Show(safe);

    // UNSAFE: this searches every collection without any rules. Never do this in a real application.
    var vector = (await embedder.EmbedAsync([question]))[0];
    var everything = new List<ScoredPoint>();
    foreach (var rule in rules.All)
        everything.AddRange(await qdrant.QueryAsync(rule.Collection, query: vector, limit: Limit));
    var top = everything.OrderByDescending(match => match.Score).Take(Limit).ToList();

    Console.WriteLine("\n===== Unsafe: search first, remove afterwards =====");
    foreach (var match in top)
        Console.WriteLine($"  {match.Score:0.000} | {(MaySee(usUser, match) ? "keep  " : "REMOVE")} | {match.Payload["title"].StringValue} | {match.Payload["section"].StringValue}");

    // Problem 1: the restricted chunks used up places in the top 5.
    Console.WriteLine($"\n  Left for the user: {top.Count(match => MaySee(usUser, match))} of {Limit}");

    // Problem 2: the application already holds the restricted text. One forgotten check, log line or prompt leaks it.
    if (top.FirstOrDefault(match => !MaySee(usUser, match)) is { } leak)
        Console.WriteLine($"  Already in memory, one mistake away from the user:\n\n{leak.Payload["text"].StringValue}");

    // Every chunk stores a product_type, taken from the JSON file beside its PDF.
    // SearchService adds the condition product_type = "..." to the access rules, and all conditions must match.
    var productQuestion = ownQuestion ?? "What is my deductible?";
    Console.WriteLine($"\n########## Part 2: product filter ##########\n\nQuestion: {productQuestion}");

    await ShowProductAsync(executive, product: null);
    await ShowProductAsync(executive, "home");
    await ShowProductAsync(executive, "travel");

    // There are two travel policies. The US user finds only the US one, and asking for that product doesn't change it.
    await ShowProductAsync(usUser, "travel");
    return 0;

    async Task ShowProductAsync(UserAccess user, string? product)
    {
        var results = await search.SearchAsync(
            user, new SearchRequest(productQuestion, SearchMode.Semantic, Product: product, Limit: 3));
        Console.WriteLine($"\n===== {user.Name}, product: {product ?? "any"} =====");
        Show(results);
    }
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

static void Show(IReadOnlyList<SearchResult> results)
{
    foreach (var result in results)
        Console.WriteLine($"  {result.Score:0.000} | {result.Title} | {result.Section}");
    if (results.Count == 0)
        Console.WriteLine("  No relevant results");
}

static bool MaySee(UserAccess user, ScoredPoint match) =>
    match.Payload["allowed_roles"].ListValue.Values.Any(role => role.StringValue == user.Role)
    && (user.Region == UserAccess.AllRegions || match.Payload["region"].StringValue == user.Region);
