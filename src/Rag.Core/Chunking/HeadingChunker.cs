using Rag.Core.Parsing;

namespace Rag.Core.Chunking;

/// <summary>Makes one chunk per section, and splits sections that are too long. Each table gets its own chunk.</summary>
public static class HeadingChunker
{
    public const string Strategy = "heading";
    public const int MaxWords = 400;
    private const string CoverSection = "Cover";

    private sealed record PageWord(string Text, int Page);

    public static List<Chunk> Split(ParsedDocument document)
    {
        var chunks = new List<Chunk>();
        var headings = new List<Heading>();
        var paragraphs = new List<List<PageWord>>();
        var tables = new List<(ParsedTable Table, string Title)>();
        var waiting = new Queue<ParsedTable>(document.Tables);
        var bodySize = document.BodyFontSize;

        foreach (var (index, line) in document.Lines.Index())
        {
            TakeTables(before: index);
            if (HeadingDetector.Detect(line, bodySize) is { } heading)
            {
                AddSection();

                // "4.2" replaces "4.1" but stays under "4". A new "5" replaces them both.
                headings.RemoveAll(existing => existing.Level >= heading.Level);
                headings.Add(heading);
                continue;
            }

            if (line.StartsParagraph || paragraphs.Count == 0)
                paragraphs.Add([]);
            AddLine(paragraphs[^1], line);
        }

        TakeTables(before: document.Lines.Count);
        AddSection();
        return chunks;

        void TakeTables(int before)
        {
            while (waiting.TryPeek(out var table) && table.AfterLine <= before)
                tables.Add((waiting.Dequeue(), TakeTitle(table)));
        }

        // A bold line directly above a table is its title, unless it is a heading. It moves from the text to the table.
        string TakeTitle(ParsedTable table)
        {
            if (table.AfterLine == 0 || document.Lines[table.AfterLine - 1] is not { IsBold: true, StartsParagraph: true } line
                || paragraphs.Count == 0 || HeadingDetector.Detect(line, bodySize) is not null)
                return "";
            paragraphs.RemoveAt(paragraphs.Count - 1);
            return line.Text;
        }

        void AddSection()
        {
            var section = headings.Count == 0 ? CoverSection : headings[^1].Text;
            var start = string.Concat(headings.Select(heading => heading.Text + "\n"));

            foreach (var part in SplitByLength(paragraphs))
            {
                var body = string.Join("\n\n", part.Select(paragraph => string.Join(' ', paragraph.Select(word => word.Text))));
                var text = start.Length == 0 ? body : $"{start}\n{body}";
                chunks.Add(new Chunk(chunks.Count + 1, part[0][0].Page, section, text, Strategy));
            }

            foreach (var (page, text) in tables.SelectMany(item => TableChunker.Split(item.Table, start, item.Title)))
                chunks.Add(new Chunk(chunks.Count + 1, page, section, text, TableChunker.Strategy));
            paragraphs.Clear();
            tables.Clear();
        }
    }

    private static void AddLine(List<PageWord> paragraph, TextLine line)
    {
        var words = line.Text.Split(' ', StringSplitOptions.RemoveEmptyEntries).Select(word => new PageWord(word, line.Page)).ToList();

        // A line can break after a hyphen. Without this, "HO-110" would become "HO- 110" and nobody could search for it.
        if (paragraph.Count > 0 && paragraph[^1].Text is { Length: > 1 } last && last.EndsWith('-'))
        {
            paragraph[^1] = paragraph[^1] with { Text = last + words[0].Text };
            words.RemoveAt(0);
        }
        paragraph.AddRange(words);
    }

    /// <summary>Fills each part with whole paragraphs until the next one would pass the limit.</summary>
    private static IEnumerable<List<List<PageWord>>> SplitByLength(List<List<PageWord>> paragraphs)
    {
        var part = new List<List<PageWord>>();
        var count = 0;

        foreach (var paragraph in paragraphs.SelectMany(SplitLongParagraph))
        {
            if (count > 0 && count + paragraph.Count > MaxWords)
            {
                yield return part;
                part = [];
                count = 0;
            }
            part.Add(paragraph);
            count += paragraph.Count;
        }

        if (count > 0)
            yield return part;
    }

    /// <summary>Splits after the last complete sentence that fits. A sentence that is too long itself is cut at the limit.</summary>
    private static IEnumerable<List<PageWord>> SplitLongParagraph(List<PageWord> paragraph)
    {
        while (paragraph.Count > MaxWords)
        {
            var sentenceEnd = paragraph.FindLastIndex(MaxWords - 1, word => word.Text[^1] is '.' or '?' or '!');
            var length = sentenceEnd < 0 ? MaxWords : sentenceEnd + 1;
            yield return paragraph[..length];
            paragraph = paragraph[length..];
        }

        if (paragraph.Count > 0)
            yield return paragraph;
    }
}
