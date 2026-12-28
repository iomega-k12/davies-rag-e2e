namespace Rag.Core.Parsing;

/// <summary>One line of text, with the details needed to recognise headings and paragraphs.</summary>
public sealed record TextLine(string Text, int Page, double FontSize, bool IsBold, bool StartsParagraph);

/// <param name="Lines">The text outside the tables.</param>
public sealed record ParsedDocument(IReadOnlyList<TextLine> Lines, int PageCount, IReadOnlyList<ParsedTable> Tables)
{
    /// <summary>The font size used for most of the words. Headings are compared with it.</summary>
    public double BodyFontSize => Lines.Count == 0
        ? 0
        : Lines.GroupBy(line => line.FontSize).MaxBy(group => group.Sum(line => line.Text.Length))!.Key;
}
