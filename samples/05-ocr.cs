#:project ../src/Rag.Core/Rag.Core.csproj
#:property PublishAot=false

// Slice 5: read a scanned page with OCR, and compare it with the original text.
//   How much does Tesseract get right, and does it know when it is wrong?
//
// Run:           dotnet run samples\05-ocr.cs
// Another page:  dotnet run samples\05-ocr.cs -- 5
//
// It needs neither .env nor Qdrant. Tesseract runs on your own machine.

using System.Text.RegularExpressions;
using Rag.Core;
using Rag.Core.Configuration;
using Rag.Core.Parsing;

Console.OutputEncoding = System.Text.Encoding.UTF8;

try
{
    var paths = ProjectPaths.Find();
    var pdf = Path.Combine(paths.Data, "us-policies", "us-home-2009.pdf");

    // 1. The normal way finds nothing, because a scan contains only images.
    var document = PdfReader.Read(pdf);
    Console.WriteLine($"Normal reading: {document.PageCount} pages, {document.Lines.Count} lines of text");

    if (!int.TryParse(args.FirstOrDefault("2"), out var number) || number < 1 || number > document.PageCount)
        throw new RagException($"Choose a page from 1 to {document.PageCount}.");

    // 2. OCR reads the image of the page.
    var page = new OcrReader(paths.OcrLanguages).Read(pdf)[number - 1];
    Console.WriteLine($"OCR:            page {number}, Tesseract is {page.Confidence:P0} sure\n");

    // 3. Real scans have no original to compare with. We have one, because this scan was made for the course.
    var originals = Regex.Split(File.ReadAllText(Path.Combine(paths.Content, "us-home-2009", "original.txt")), @"=== Page \d+ ===");
    var expected = Words(originals[number]);
    var (marked, correct) = Compare(expected, Words(page.Text));

    Console.WriteLine(marked);
    Console.WriteLine($"\n{correct} of {expected.Length} words are right ({(double)correct / expected.Length:P1})");
    Console.WriteLine("[read|original] marks a mistake. [read|] was never there, and [|original] was missed.");
    return 0;
}
catch (RagException ex)
{
    Console.Error.WriteLine($"\nStopped: {ex.Message}");
    return 1;
}

static string[] Words(string text) => text.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries);

// Finds the longest list of words that both texts share in the same order. Everything in between is a mistake.
static (string Marked, int Correct) Compare(string[] original, string[] read)
{
    var shared = new int[original.Length + 1, read.Length + 1];
    for (var i = original.Length - 1; i >= 0; i--)
        for (var j = read.Length - 1; j >= 0; j--)
            shared[i, j] = original[i] == read[j] ? shared[i + 1, j + 1] + 1 : Math.Max(shared[i + 1, j], shared[i, j + 1]);

    var output = new List<string>();
    var (wrong, missed) = (new List<string>(), new List<string>());
    for (int i = 0, j = 0; i < original.Length || j < read.Length;)
    {
        if (i < original.Length && j < read.Length && original[i] == read[j])
        {
            AddMistake();
            output.Add(read[j++]);
            i++;
        }
        else if (j == read.Length || (i < original.Length && shared[i + 1, j] >= shared[i, j + 1]))
            missed.Add(original[i++]);
        else
            wrong.Add(read[j++]);
    }
    AddMistake();
    return (string.Join(' ', output), shared[0, 0]);

    void AddMistake()
    {
        if (wrong.Count + missed.Count > 0)
            output.Add($"[{string.Join(' ', wrong)}|{string.Join(' ', missed)}]");
        wrong.Clear();
        missed.Clear();
    }
}
