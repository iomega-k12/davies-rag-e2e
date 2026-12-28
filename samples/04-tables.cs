#:project ../src/Rag.Core/Rag.Core.csproj
#:property PublishAot=false

// Slice 4: the same table, read as plain text and read as a table.
//   One policy, one question, two ways to read. In which result can you tell what each figure means?
//
// Run:               dotnet run samples\04-tables.cs
// Another question:  dotnet run samples\04-tables.cs -- "How much is towing abroad with the Premium plan?"
//
// It needs .env but not Qdrant: the vectors are compared right here, as in sample 01.

using System.ClientModel;
using Rag.Core;
using Rag.Core.Chunking;
using Rag.Core.Configuration;
using Rag.Core.Embeddings;
using Rag.Core.Parsing;

Console.OutputEncoding = System.Text.Encoding.UTF8;

try
{
    var question = args.Length > 0
        ? string.Join(' ', args)
        : "What is the collision deductible for a driver aged 22 at another garage with the Premium plan?";
    var paths = ProjectPaths.Find();
    var embedder = new Embedder(Settings.Load(paths.EnvFile));
    var pdf = Path.Combine(paths.Data, "eu-policies", "eu-auto.pdf");
    var questionVector = (await embedder.EmbedAsync([question]))[0];

    Console.WriteLine($"Question: {question}");

    // Plain text keeps the figures, but not the columns they were in.
    await ShowBestAsync("Read as plain text", HeadingChunker.Split(PdfReader.Read(pdf, findTables: false)));

    // Table reading writes the column name beside every figure.
    await ShowBestAsync("Read as a table", HeadingChunker.Split(PdfReader.Read(pdf)));
    return 0;

    async Task ShowBestAsync(string name, List<Chunk> chunks)
    {
        var vectors = await embedder.EmbedAsync([.. chunks.Select(chunk => chunk.Text)]);
        var best = chunks.Zip(vectors, (chunk, vector) => (Chunk: chunk, Score: CosineSimilarity(questionVector, vector))).MaxBy(match => match.Score);

        Console.WriteLine($"\n===== {name}: best score {best.Score:0.000}, page {best.Chunk.Page} =====\n");
        Console.WriteLine(best.Chunk.Text);
    }
}
catch (RagException ex)
{
    Console.Error.WriteLine($"\nStopped: {ex.Message}");
    return 1;
}
catch (ClientResultException ex)
{
    Console.Error.WriteLine($"\nStopped: Azure returned an error ({ex.Status}). Check the values in .env.");
    return 1;
}

// 1 means the same direction, so the same meaning. 0 means unrelated. Qdrant does the same calculation for us.
static double CosineSimilarity(float[] a, float[] b)
{
    double dot = 0, lengthA = 0, lengthB = 0;
    for (var i = 0; i < a.Length; i++)
    {
        dot += a[i] * b[i];
        lengthA += a[i] * a[i];
        lengthB += b[i] * b[i];
    }
    return dot / (Math.Sqrt(lengthA) * Math.Sqrt(lengthB));
}
