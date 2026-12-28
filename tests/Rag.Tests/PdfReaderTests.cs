using Rag.Core.Chunking;
using Rag.Core.Generation;
using Rag.Core.Parsing;

namespace Rag.Tests;

/// <summary>Makes a small PDF and reads it back. Creating the PDF needs Windows fonts.</summary>
public sealed class PdfReaderTests : IDisposable
{
    private readonly string _folder = Directory.CreateTempSubdirectory("rag-tests-").FullName;

    [Fact]
    public void Keeps_text_pages_and_paragraphs_and_drops_the_footer()
    {
        var longParagraph = string.Join(' ', Enumerable.Repeat("We cover sudden damage to your home", 20)) + ".";
        var document = ReadBack(new() { ["1.1"] = $"{longParagraph}\n\nSecond paragraph.", ["2.1"] = "1. Call the police.\n2. Call us." });
        var chunks = HeadingChunker.Split(document);

        Assert.Equal(3, document.PageCount);
        Assert.DoesNotContain(document.Lines, line => line.Text.Contains("| Page"));
        Assert.Equal(["Cover", "1.1 Fire", "2.1 Steps"], chunks.Select(chunk => chunk.Section));
        Assert.Equal([1, 2, 3], chunks.Select(chunk => chunk.Page));
        Assert.Equal($"1 Events\n1.1 Fire\n\n{longParagraph}\n\nSecond paragraph.", chunks[1].Text);
        Assert.Equal("2 Claims\n2.1 Steps\n\n1. Call the police.\n\n2. Call us.", chunks[2].Text);
    }

    public void Dispose() => Directory.Delete(_folder, recursive: true);

    private ParsedDocument ReadBack(Dictionary<string, string> texts)
    {
        var outline = new PolicyOutline(
            "Sample policy", "Northwind Mutual", "home", "HO-100", "us-policies", [],
            [
                new PolicyChapter("1", "Events", [new PolicySection("1.1", "Fire", "", 50, [])]),
                new PolicyChapter("2", "Claims", [new PolicySection("2.1", "Steps", "", 50, [])]),
            ]);
        var path = Path.Combine(_folder, "sample.pdf");
        PolicyPdfBuilder.Save(outline, texts, path);
        return PdfReader.Read(path);
    }
}
