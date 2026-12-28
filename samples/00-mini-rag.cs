#:package OpenAI
#:package PdfPig
#:package PDFsharp-MigraDoc
#:package Qdrant.Client
#:property PublishAot=false

// Slice 0: the whole Pre-RAG workflow in one file.
//   PDF -> text -> chunks -> embeddings -> Qdrant -> semantic search
//
// Run:           dotnet run samples\00-mini-rag.cs
// One question:  dotnet run samples\00-mini-rag.cs -- "Is flood damage covered?"

using System.ClientModel;
using Grpc.Core;
using MigraDoc.Rendering;
using OpenAI;
using OpenAI.Embeddings;
using PdfSharp.Fonts;
using Qdrant.Client;
using Qdrant.Client.Grpc;
using UglyToad.PdfPig;
using UglyToad.PdfPig.DocumentLayoutAnalysis.TextExtractor;
using MigraDocument = MigraDoc.DocumentObjectModel.Document;

const string Collection = "demo";
const int WordsPerChunk = 60;
const int OverlapWords = 15;
const int ResultCount = 3;

(string Heading, string Body)[] policy =
[
    ("1. What this policy covers",
     "Northwind Mutual covers your home against fire, lightning, windstorm, hail and theft. The most we pay for damage to the building is 350,000 dollars for each event."),
    ("2. Water damage",
     "We cover sudden and accidental water damage, such as a burst pipe. We do not cover flood, rising ground water, or leaks that continued for more than 14 days before you reported them."),
    ("3. Your deductible",
     "You pay the first 1,000 dollars of each claim. For windstorm and hail claims, you pay the first 2,500 dollars instead."),
    ("4. How to make a claim",
     "Tell us about the loss within 30 days. Send photographs, a list of damaged items and any repair estimates. For theft, also send the police report number. We reply within 10 business days of receiving your documents."),
    ("5. Cancelling the policy",
     "You can cancel at any time by writing to us. We refund the unused part of your premium within 21 days. We can cancel for non-payment after giving you 15 days of written notice."),
];

try
{
    var root = Path.GetFullPath(Path.Combine((string)AppContext.GetData("EntryPointFileDirectoryPath")!, ".."));
    var settings = ReadSettings(Path.Combine(root, ".env"));

    using var qdrant = new QdrantClient("127.0.0.1", 6334);
    await qdrant.HealthAsync();

    var embedder = new EmbeddingClient(
        settings["AZURE_OPENAI_EMBEDDING_DEPLOYMENT"],
        new ApiKeyCredential(settings["AZURE_OPENAI_API_KEY"]),
        new OpenAIClientOptions { Endpoint = new Uri(settings["AZURE_OPENAI_ENDPOINT"]) });

    var pdfPath = Path.Combine(root, "data", "00-mini-rag.pdf");
    CreatePdf(pdfPath);
    Step(1, "Create PDF", pdfPath);

    var text = ReadPdf(pdfPath);
    Step(2, "Read text", $"{text.Length} characters");

    var chunks = SplitIntoChunks(text);
    Step(3, "Split into chunks", $"{chunks.Count} chunks of up to {WordsPerChunk} words, {OverlapWords} words shared with the previous one");

    var vectors = await EmbedAsync(chunks);
    Step(4, "Embed", $"{vectors.Count} vectors of {vectors[0].Length} numbers");
    Console.WriteLine($"     Chunk 1 starts with: [{string.Join(", ", vectors[0].Take(4).Select(n => n.ToString("0.0000")))}, ...]");

    await StoreAsync(chunks, vectors);
    Step(5, "Store in Qdrant", $"{await qdrant.CountAsync(Collection)} points in collection '{Collection}'");

    Step(6, "Ask a question", args.Length > 0 ? "" : "type one, or press Enter to finish");
    if (args.Length > 0)
    {
        await SearchAsync(string.Join(' ', args));
        return 0;
    }

    while (true)
    {
        Console.Write("\nQuestion: ");
        var question = Console.ReadLine();
        if (string.IsNullOrWhiteSpace(question))
            return 0;
        await SearchAsync(question);
    }

    async Task<List<float[]>> EmbedAsync(IReadOnlyList<string> texts)
    {
        OpenAIEmbeddingCollection result = await embedder.GenerateEmbeddingsAsync(texts);
        return [.. result.Select(e => e.ToFloats().ToArray())];
    }

    async Task StoreAsync(List<string> texts, List<float[]> embeddings)
    {
        // Start from an empty collection so a second run leaves no duplicates.
        if (await qdrant.CollectionExistsAsync(Collection))
            await qdrant.DeleteCollectionAsync(Collection);

        await qdrant.CreateCollectionAsync(Collection, new VectorParams
        {
            Size = (ulong)embeddings[0].Length,
            Distance = Distance.Cosine,
        });

        var points = texts.Select((chunk, i) => new PointStruct
        {
            Id = (ulong)(i + 1),
            Vectors = embeddings[i],
            Payload = { ["text"] = chunk, ["chunk_index"] = i + 1 },
        }).ToList();

        await qdrant.UpsertAsync(Collection, points);
    }

    async Task SearchAsync(string question)
    {
        // The question must be embedded with the same model as the chunks, or the vectors can't be compared.
        var questionVector = (await EmbedAsync([question]))[0];
        var matches = await qdrant.QueryAsync(Collection, query: questionVector, limit: ResultCount);

        Console.WriteLine($"\nClosest chunks to: {question}");
        foreach (var match in matches)
            Console.WriteLine($"\n  score {match.Score:0.000} | chunk {match.Payload["chunk_index"].IntegerValue}\n  {match.Payload["text"].StringValue}");
    }
}
catch (SettingsException ex)
{
    return Fail(ex.Message);
}
catch (RpcException ex) when (ex.StatusCode is StatusCode.Unavailable or StatusCode.DeadlineExceeded)
{
    return Fail("Can't reach Qdrant on port 6334. Start it with: docker compose up -d");
}
catch (ClientResultException ex)
{
    return Fail(ex.Status switch
    {
        401 or 403 => "Azure rejected the key. Check AZURE_OPENAI_API_KEY and AZURE_OPENAI_ENDPOINT in .env.",
        404 => "Azure can't find the deployment. Check AZURE_OPENAI_EMBEDDING_DEPLOYMENT and AZURE_OPENAI_ENDPOINT in .env.",
        _ => $"Azure returned an error ({ex.Status}): {ex.Message}",
    });
}

void CreatePdf(string path)
{
    // Uses the fonts installed with Windows. Other systems need a font resolver.
    GlobalFontSettings.UseWindowsFontsUnderWindows = true;

    var document = new MigraDocument();
    document.Styles["Normal"]!.Font.Name = "Arial";
    var title = document.Styles.AddStyle("Title", "Normal");
    title.Font.Size = 18;
    title.Font.Bold = true;
    document.Styles["Heading1"]!.Font.Size = 13;
    document.Styles["Heading1"]!.Font.Bold = true;
    document.Styles["Heading1"]!.ParagraphFormat.SpaceBefore = 12;

    var section = document.AddSection();
    section.AddParagraph("Northwind Mutual: Home Insurance Policy (sample)", "Title");
    foreach (var (heading, body) in policy)
    {
        section.AddParagraph(heading, "Heading1");
        section.AddParagraph(body);
    }

    var renderer = new PdfDocumentRenderer { Document = document };
    renderer.RenderDocument();
    Directory.CreateDirectory(Path.GetDirectoryName(path)!);
    renderer.PdfDocument.Save(path);
}

static string ReadPdf(string path)
{
    using var pdf = PdfDocument.Open(path);
    return string.Join('\n', pdf.GetPages().Select(page => ContentOrderTextExtractor.GetText(page)));
}

static List<string> SplitIntoChunks(string text)
{
    var words = text.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries);
    var chunks = new List<string>();
    for (var start = 0; start < words.Length; start += WordsPerChunk - OverlapWords)
    {
        chunks.Add(string.Join(' ', words.Skip(start).Take(WordsPerChunk)));
        if (start + WordsPerChunk >= words.Length)
            break;
    }
    return chunks;
}

static Dictionary<string, string> ReadSettings(string path)
{
    string[] required = ["AZURE_OPENAI_ENDPOINT", "AZURE_OPENAI_API_KEY", "AZURE_OPENAI_EMBEDDING_DEPLOYMENT"];

    if (!File.Exists(path))
        throw new SettingsException("No .env file found. Copy .env.example to .env and fill in your values.");

    var settings = File.ReadLines(path)
        .Select(line => line.Trim())
        .Where(line => !line.StartsWith('#') && line.Contains('='))
        .Select(line => line.Split('=', 2))
        .ToDictionary(pair => pair[0].Trim(), pair => pair[1].Trim().Trim('"'));

    var missing = required.Where(name => settings.GetValueOrDefault(name) is not { Length: > 0 } value || value.Contains('<')).ToList();
    return missing.Count == 0
        ? settings
        : throw new SettingsException($"Missing in .env: {string.Join(", ", missing)}");
}

static void Step(int number, string title, string detail) =>
    Console.WriteLine($"[{number}/6] {title}{(detail.Length > 0 ? ": " : "")}{detail}");

static int Fail(string message)
{
    Console.Error.WriteLine($"\nStopped: {message}");
    return 1;
}

class SettingsException(string message) : Exception(message);
