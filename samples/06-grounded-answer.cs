#:project ../src/Rag.Core/Rag.Core.csproj
#:property PublishAot=false

// Phase 1: the same question, asked without and with documents.
//   Which answer would you trust, and how could you check it?
//
// Run "ingest" first, because this reads the chunks it stored.
// Run:               dotnet run samples\06-grounded-answer.cs
// Another question:  dotnet run samples\06-grounded-answer.cs -- "How much time do I have to tell you about damage to my home?"

using System.ClientModel;
using Grpc.Core;
using Microsoft.Extensions.AI;
using Qdrant.Client;
using Rag.Core;
using Rag.Core.Access;
using Rag.Core.Configuration;
using Rag.Core.Embeddings;
using Rag.Core.Models;
using Rag.Core.Search;

try
{
    var question = args.Length > 0 ? string.Join(' ', args) : "How long can my house stand empty before you treat it as vacant?";
    var paths = ProjectPaths.Find();
    var settings = Settings.Load(paths.EnvFile);
    var rules = FolderRules.Load(Path.Combine(paths.Data, "..", "src", "Rag.Core", "Configuration", "folders.json"));
    using var qdrant = new QdrantClient(settings.QdrantHost, settings.QdrantPort);
    var model = ChatClientFactory.Create(settings);

    Console.WriteLine($"Question: {question}");

    // 1. Without RAG: the model has never seen these documents.
    var fromMemory = await model.GetResponseAsync(question);
    Console.WriteLine($"\n===== Without documents =====\n{fromMemory.Text}");

    // 2. Retrieval: find the chunks that this user may see.
    var user = new UserAccess("US business user", "business_user", "US");
    var chunks = await new SearchService(qdrant, new Embedder(settings), rules).SearchAsync(user, new SearchRequest(question));

    // 3. Augmentation: put them into the prompt, each with a number.
    var sources = string.Join("\n\n", chunks.Select((chunk, index) => $"[{index + 1}] {chunk.Title}, page {chunk.Page}\n{chunk.Text}"));
    var prompt = $"""
        Answer only from these sources, and cite the number of each source you use.
        If they don't answer the question, say so.

        SOURCES
        {sources}

        QUESTION
        {question}
        """;
    Console.WriteLine($"\n===== The prompt has {chunks.Count} sources and {prompt.Length:N0} characters =====");

    // 4. Generation: the same model, now with something to read.
    var grounded = await model.GetResponseAsync(prompt);
    Console.WriteLine($"\n===== With documents =====\n{grounded.Text}\n");
    for (var i = 0; i < chunks.Count; i++)
        Console.WriteLine($"  [{i + 1}] {chunks[i].Title}, page {chunks[i].Page}, {chunks[i].Section}");

    // This is the idea only. The "ask" command also checks the source numbers, handles two editions and declines safely.
    return 0;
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
catch (ClientResultException ex)
{
    Console.Error.WriteLine($"\nStopped: Azure returned an error ({ex.Status}). Check the values in .env.");
    return 1;
}
