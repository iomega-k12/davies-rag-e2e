using Rag.Core.Configuration;

namespace Rag.Core.Generation;

/// <summary>The hand-written plan for one policy. The LLM fills in the text of each section.</summary>
public sealed record PolicyOutline(
    string Title,
    string Insurer,
    string ProductType,
    string ProductCode,
    string Folder,
    string[] Facts,
    PolicyChapter[] Chapters)
{
    public IEnumerable<PolicySection> Sections => Chapters.SelectMany(chapter => chapter.Sections);

    public static PolicyOutline Load(string path) => JsonFile.Read<PolicyOutline>(path);
}

public sealed record PolicyChapter(string Number, string Title, PolicySection[] Sections);

/// <param name="MustMention">Exact words the text has to contain, so every section agrees with the facts.</param>
public sealed record PolicySection(string Number, string Title, string Brief, int Words, string[] MustMention);
