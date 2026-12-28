#:project ../src/Rag.Core/Rag.Core.csproj
#:property PublishAot=false

// Slice 1: fixed-size chunks and heading chunks, side by side.
//   One policy, one question, two ways to split. Which result would you rather read?
//
// Run:               dotnet run samples\01-chunking.cs
// Another question:  dotnet run samples\01-chunking.cs -- "How do I cancel?"
//
// It needs .env but not Qdrant: the vectors are compared right here, so you can see the calculation.

using System.ClientModel;
using Rag.Core;
using Rag.Core.Chunking;
using Rag.Core.Configuration;
using Rag.Core.Embeddings;
using Rag.Core.Parsing;

// About the size of a typical section, so the comparison is fair.
const int WordsPerChunk = 250;
const int OverlapWords = 40;

try
{
    var question = args.Length > 0 ? string.Join(' ', args) : "Is flood damage covered?";
    var paths = ProjectPaths.Find();
    var embedder = new Embedder(Settings.Load(paths.EnvFile));
    var document = PdfReader.Read(Path.Combine(paths.Data, "us-policies", "us-home.pdf"));

    var fixedChunks = SplitByWordCount(document);
    var headingChunks = HeadingChunker.Split(document).Select(chunk => chunk.Text).ToList();
    var questionVector = (await embedder.EmbedAsync([question]))[0];

    Console.WriteLine($"Question: {question}");
    await ShowBestAsync("Fixed size", fixedChunks);
    await ShowBestAsync("By heading", headingChunks);
    return 0;

    async Task ShowBestAsync(string name, List<string> chunks)
    {
        var vectors = await embedder.EmbedAsync(chunks);
        var best = chunks.Zip(vectors, (text, vector) => (Text: text, Score: CosineSimilarity(questionVector, vector))).MaxBy(match => match.Score);

        Console.WriteLine($"\n===== {name}: {chunks.Count} chunks, best score {best.Score:0.000} =====\n");
        Console.WriteLine(best.Text);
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

// Counts words and ignores everything else, like slice 0.
static List<string> SplitByWordCount(ParsedDocument document)
{
    var words = document.Lines.SelectMany(line => line.Text.Split(' ', StringSplitOptions.RemoveEmptyEntries)).ToList();
    var chunks = new List<string>();
    for (var start = 0; start < words.Count; start += WordsPerChunk - OverlapWords)
    {
        chunks.Add(string.Join(' ', words.Skip(start).Take(WordsPerChunk)));
        if (start + WordsPerChunk >= words.Count)
            break;
    }
    return chunks;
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
