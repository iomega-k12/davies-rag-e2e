#:project ../src/Rag.Core/Rag.Core.csproj
#:property PublishAot=false

// Phase 5: one stored answer, and several questions that are close to it.
//   Which of them may get the stored answer? Guess first, then look at the similarity.
//
// This needs Azure and Redis, but not Qdrant: docker compose up -d redis
// Run:              dotnet run samples\10-semantic-cache.cs
// Another question: dotnet run samples\10-semantic-cache.cs -- "Does the policy pay if my bag is taken from the car?"

using Rag.Core;
using Rag.Core.Access;
using Rag.Core.Answering;
using Rag.Core.Caching;
using Rag.Core.Configuration;
using Rag.Core.Embeddings;
using Rag.Core.Models;
using Rag.Core.Search;
using Rag.Core.Storage;

const string Stored = "Is theft from my car covered?";
string[] questions = args.Length > 0 ? [string.Join(' ', args)] :
[
    Stored,
    "Do you pay if someone steals something out of my car?",   // other words, same meaning
    "Is theft of my car covered?",                             // one small word, another meaning
    "Is theft from my home covered?",                          // another product: found in code
];

try
{
    var settings = Settings.Load(ProjectPaths.Find().EnvFile);
    var embedder = new Embedder(settings);
    await using var redis = await RedisSemanticCache.ConnectAsync(settings, lifetime: TimeSpan.FromMinutes(1));
    await redis.CountAsync();   // stops here if Redis isn't running
    var cache = new AnswerCache(redis, embedder, new SameQuestionChecker(ChatClientFactory.Create(settings)), new FixedDocuments(), "sample");

    var us = new UserAccess("US business user", "business_user", "US");
    var executive = new UserAccess("Executive", "executive", UserAccess.AllRegions);

    // Normally, the pipeline does this after an answer has passed all checks.
    var vector = (await embedder.EmbedAsync([Stored]))[0];
    var slot = (await cache.FindSameAsync(us, new SearchRequest(Stored), Stored)).Slot!;
    await cache.StoreAsync(slot with { Vector = vector }, new Answer(true, "Yes, up to $500 [1].", []));
    Console.WriteLine($"Stored for a US user:\n  {Stored}\n");

    Console.WriteLine("Similarity  Result");
    foreach (var question in questions)
        await AskAsync(us, question);
    await AskAsync(executive, Stored);   // exactly the same question, but another access group
    return 0;

    async Task AskAsync(UserAccess user, string question)
    {
        var similarity = vector.Zip((await embedder.EmbedAsync([question]))[0], (a, b) => a * b).Sum();

        // First the same text, which needs no model. Then the meaning.
        var lookup = await cache.FindSameAsync(user, new SearchRequest(question), question);
        if (lookup is { Answer: null, Slot: { } empty })
            lookup = await cache.FindSimilarAsync(empty);
        Console.WriteLine($"  {similarity:0.00}      {(lookup.Answer is null ? "not from the cache" : "FROM THE CACHE"),-19} {lookup.Detail}\n              {user.Name}: {question}");
    }
}
catch (RagException ex)
{
    Console.Error.WriteLine($"\nStopped: {ex.Message}");
    return 1;
}

/// <summary>Stands in for the documents in Qdrant, which don't change here.</summary>
internal sealed class FixedDocuments : IDocumentVersion
{
    public Task<string> GetAsync(UserAccess user, CancellationToken cancel = default) => Task.FromResult("1");
}
