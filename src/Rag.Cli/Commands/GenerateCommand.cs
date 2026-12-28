using Rag.Core;
using Rag.Core.Configuration;
using Rag.Core.Generation;
using Rag.Core.Pipeline;

namespace Rag.Cli.Commands;

/// <summary>Writes the sample policies: outline -> text -> PDF.</summary>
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
            var outline = PolicyOutline.Load(outlinePath);
            var contentFolder = Path.GetDirectoryName(outlinePath)!;
            var pdfPath = Path.Combine(paths.Data, outline.Folder, Path.GetFileName(contentFolder) + ".pdf");
            var infoPath = DocumentInfo.PathFor(pdfPath);
            var writer = new PolicyWriter(generator, contentFolder, Console.WriteLine);

            Console.WriteLine($"{outline.Title} ({outline.ProductCode})");
            if (reset)
            {
                writer.Reset(outline);
                File.Delete(pdfPath);
            }

            var policy = await writer.WriteAsync(outline);
            Console.WriteLine($"  Text: {policy.Texts.Count} sections, {policy.LlmCalls} LLM calls");

            // An unchanged policy keeps its PDF, because a new PDF would look like a changed document.
            if (policy.LlmCalls == 0 && File.Exists(pdfPath) && File.Exists(infoPath))
            {
                Console.WriteLine("  PDF:  already up to date");
                continue;
            }

            PolicyPdfBuilder.Save(outline, policy.Texts, pdfPath);
            JsonFile.Write(infoPath, new DocumentInfo(outline.Title, outline.ProductType, outline.ProductCode));
            Console.WriteLine($"  PDF:  {pdfPath}");
        }

        return 0;
    }
}
