using Rag.Core;
using Rag.Core.Configuration;
using Rag.Core.Parsing;

namespace Rag.Tests;

/// <summary>Reads the scanned sample policy. Tesseract runs on this machine, so no service is called.</summary>
public class OcrReaderTests
{
    private static readonly ProjectPaths Paths = new(FindRoot());
    private static string Pdf(string name) => Path.Combine(Paths.Data, "us-policies", name);

    [Fact]
    public void Recognises_a_scan()
    {
        var scan = PdfReader.Read(Pdf("us-home-2009.pdf"));

        Assert.True(scan.IsScanned);
        Assert.Equal([1, 2, 3, 4, 5, 6], scan.ImagePages);
        Assert.False(PdfReader.Read(Pdf("us-home.pdf")).IsScanned);
    }

    [Fact]
    public void Reads_the_scanned_pages()
    {
        var pages = new OcrReader(Paths.OcrLanguages).Read(Pdf("us-home-2009.pdf"));

        Assert.Equal([1, 2, 3, 4, 5, 6], pages.Select(page => page.Page));
        Assert.All(pages, page => Assert.InRange(page.Confidence, 0.8, 1));
        Assert.Contains("Theft of jewelry, watches and furs: $1,000", pages[1].Text);
    }

    [Fact]
    public void Explains_a_missing_language_file()
    {
        var error = Assert.Throws<RagException>(() => new OcrReader(Path.GetTempPath()).Read(Pdf("us-home-2009.pdf")));

        Assert.Contains("eng.traineddata", error.Message);
    }

    private static string FindRoot()
    {
        var folder = new DirectoryInfo(AppContext.BaseDirectory);
        while (folder is not null && !File.Exists(Path.Combine(folder.FullName, "EnterpriseRag.slnx")))
            folder = folder.Parent;
        return folder?.FullName ?? throw new InvalidOperationException("EnterpriseRag.slnx not found.");
    }
}
