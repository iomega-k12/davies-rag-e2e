using Rag.Core.Configuration;

namespace Rag.Core.Generation;

/// <summary>The hand-written plan for one document. The LLM fills in the text of each section.</summary>
/// <param name="Kind">What the LLM is asked to write, such as "US home insurance policy".</param>
/// <param name="Style">How it should sound.</param>
/// <param name="PageFormat">Letter or A4.</param>
/// <param name="ProductType">Empty for documents without a product, such as financial reports.</param>
public sealed record DocumentOutline(
    string Title,
    string Insurer,
    string Kind,
    string Style,
    string PageFormat,
    string Folder,
    string[] Facts,
    OutlineChapter[] Chapters,
    string? ProductType = null,
    string? ProductCode = null)
{
    public IEnumerable<OutlineSection> Sections => Chapters.SelectMany(chapter => chapter.Sections);

    public string FullTitle => ProductCode is null ? Title : $"{Title} ({ProductCode})";

    public static DocumentOutline Load(string path) => JsonFile.Read<DocumentOutline>(path);
}

public sealed record OutlineChapter(string Number, string Title, OutlineSection[] Sections);

/// <param name="MustMention">Exact words the text has to contain, so every section agrees with the facts.</param>
public sealed record OutlineSection(string Number, string Title, string Brief, int Words, string[] MustMention);
