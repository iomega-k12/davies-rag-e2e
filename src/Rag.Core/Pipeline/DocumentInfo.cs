using Rag.Core.Configuration;

namespace Rag.Core.Pipeline;

/// <summary>The JSON file beside a PDF. It describes the document but never grants access to it.</summary>
public sealed record DocumentInfo(string Title, string? ProductType = null, string? ProductCode = null)
{
    public static string PathFor(string pdfPath) => Path.ChangeExtension(pdfPath, ".json");

    public static DocumentInfo LoadFor(string pdfPath) => JsonFile.Read<DocumentInfo>(PathFor(pdfPath));
}
