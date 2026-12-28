using Rag.Core;
using Rag.Core.Configuration;
using Rag.Core.Generation;
using Rag.Core.Pipeline;

namespace Rag.Cli.Commands;

/// <summary>Writes the sample documents: outline -> text -> PDF.</summary>
internal static class GenerateCommand
{
    public static async Task<int> RunAsync(ProjectPaths paths, bool reset)
    {
        var generator = new AzureTextGenerator(Settings.Load(paths.EnvFile));
        var outlines = Directory.Exists(paths.Content)
            ? Directory.GetFiles(paths.Content, "outline.json", SearchOption.AllDirectories)
            : [];
        if (outlines.Length == 0)
            throw new RagException($"No outline.json found under {paths.Content}.");

        foreach (var outlinePath in outlines)
        {
            var outline = DocumentOutline.Load(outlinePath);
            var contentFolder = Path.GetDirectoryName(outlinePath)!;
            var pdfPath = Path.Combine(paths.Data, outline.Folder, Path.GetFileName(contentFolder) + ".pdf");
            var infoPath = DocumentInfo.PathFor(pdfPath);
            var writer = new DocumentWriter(generator, contentFolder, Console.WriteLine);

            Console.WriteLine(outline.FullTitle);
            if (reset)
            {
                writer.Reset(outline);
                File.Delete(pdfPath);
            }

            var document = await writer.WriteAsync(outline);
            Console.WriteLine($"  Text: {document.Texts.Count} sections, {document.LlmCalls} LLM calls");

            // An unchanged document keeps its PDF, because a new PDF would look like a changed document.
            if (document.LlmCalls == 0 && File.Exists(pdfPath) && File.Exists(infoPath))
            {
                Console.WriteLine("  PDF:  already up to date");
                continue;
            }

            DocumentPdfBuilder.Save(outline, document.Texts, pdfPath);
            JsonFile.Write(infoPath, new DocumentInfo(outline.Title, outline.ProductType, outline.ProductCode));
            Console.WriteLine($"  PDF:  {pdfPath}");
        }

        return 0;
    }
}
