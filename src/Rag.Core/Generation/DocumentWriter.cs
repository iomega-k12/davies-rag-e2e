using System.Text.RegularExpressions;

namespace Rag.Core.Generation;

/// <param name="Texts">The text of each section, by section number.</param>
public sealed record WrittenDocument(IReadOnlyDictionary<string, string> Texts, int LlmCalls);

/// <summary>Writes a document section by section. Finished sections are kept in files, so you pay for each one once.</summary>
public sealed partial class DocumentWriter(ITextGenerator generator, string contentFolder, Action<string>? log = null)
{
    private const int Attempts = 2;
    private const int SectionsAtOnce = 4;

    public async Task<WrittenDocument> WriteAsync(DocumentOutline outline)
    {
        var missing = outline.Chapters
            .SelectMany(chapter => chapter.Sections, (chapter, section) => (Chapter: chapter, Section: section))
            .Where(item => !File.Exists(FileFor(item.Section)))
            .ToList();
        var calls = 0;

        // Sections don't depend on each other, so a few are written at the same time.
        await Parallel.ForEachAsync(missing, new ParallelOptions { MaxDegreeOfParallelism = SectionsAtOnce }, async (item, _) =>
        {
            log?.Invoke($"  Writing {item.Section.Number} {item.Section.Title}");
            var (text, used) = await WriteSectionAsync(outline, item.Chapter, item.Section);
            Interlocked.Add(ref calls, used);

            // Saved straight away, so an interrupted run continues from here.
            await File.WriteAllTextAsync(FileFor(item.Section), text + "\n", CancellationToken.None);
        });

        var texts = outline.Sections.ToDictionary(section => section.Number, section => Normalise(File.ReadAllText(FileFor(section))));
        CheckFigures(outline, texts);
        return new WrittenDocument(texts, calls);
    }

    /// <summary>Deletes the written sections. The outline stays.</summary>
    public void Reset(DocumentOutline outline)
    {
        foreach (var section in outline.Sections)
            File.Delete(FileFor(section));
    }

    /// <summary>Saved texts are checked too, because people can write or change them by hand.</summary>
    private static void CheckFigures(DocumentOutline outline, Dictionary<string, string> texts)
    {
        var problems = texts
            .Select(item => (Section: item.Key, Figures: FigureChecker.FindUnknown(item.Value, outline)))
            .Where(item => item.Figures.Count > 0)
            .Select(item => $"{item.Section}: {string.Join(", ", item.Figures)}")
            .ToList();
        if (problems.Count > 0)
            throw new RagException($"{outline.FullTitle} contains figures that aren't in its outline.\n{AsList(problems)}\nCorrect the text or add the fact.");
    }

    private string FileFor(OutlineSection section) => Path.Combine(contentFolder, $"{section.Number}.md");

    private async Task<(string Text, int Calls)> WriteSectionAsync(DocumentOutline outline, OutlineChapter chapter, OutlineSection section)
    {
        var instructions = BuildInstructions(outline);
        var request = BuildRequest(outline, chapter, section);
        List<string> problems = [];

        for (var attempt = 1; attempt <= Attempts; attempt++)
        {
            var correction = problems.Count == 0 ? "" : $"\n\nYour last answer had these problems. Fix them:\n{AsList(problems)}";
            var text = Normalise(await generator.GenerateAsync(instructions, request + correction));

            problems = FindProblems(outline, section, text);
            if (problems.Count == 0)
                return (text, attempt);
        }

        throw new RagException($"Section {section.Number} wasn't saved. {string.Join(" ", problems)} Run generate again to retry.");
    }

    private static string BuildInstructions(DocumentOutline outline) => $"""
        You write sections of a sample {outline.Kind} for a fictional insurer.
        {outline.Style}

        Rules:
        - Return only the text of the section. Don't repeat its heading and don't add other headings.
        - Write paragraphs separated by a blank line. Keep each paragraph under 120 words.
        - For a list, put each item on its own line, starting with "- ". For steps, use "1. ", "2. " and so on.
        - Don't use bold, tables or any other formatting.
        - Use only the amounts and time limits from the facts. Never invent another one.
        - Copy amounts and time limits exactly as they are written in the facts.
        - Don't refer to other sections by number.
        - Don't name real companies, people, laws or states.
        """;

    private static string BuildRequest(DocumentOutline outline, OutlineChapter chapter, OutlineSection section) => $"""
        Document: {outline.FullTitle} from {outline.Insurer}

        Facts:
        {AsList(outline.Facts)}

        Write this section:
        Chapter: {chapter.Title}
        Section: {section.Title}
        Content: {section.Brief}
        Length: about {section.Words} words
        Exact words to include: {(section.MustMention.Length == 0 ? "none" : string.Join("; ", section.MustMention))}{DescribeTables(section)}
        """;

    private static string DescribeTables(OutlineSection section) => section.Tables is not { Length: > 0 } tables
        ? ""
        : "\n\nThese tables are printed after your text. Explain them without repeating every row:\n" + string.Join("\n\n", tables.Select(table =>
            $"{table.Title}\n{string.Join(" | ", table.FullColumns)}\n{string.Join('\n', table.Rows.Select(row => string.Join(" | ", row)))}"));

    private static List<string> FindProblems(DocumentOutline outline, OutlineSection section, string text)
    {
        if (text.Length == 0)
            return ["The text is empty."];

        var problems = section.MustMention
            .Where(fact => !text.Contains(fact, StringComparison.OrdinalIgnoreCase))
            .Select(fact => $"\"{fact}\" is missing.")
            .ToList();

        problems.AddRange(FigureChecker.FindUnknown(text, outline).Select(figure => $"\"{figure}\" isn't in the facts."));

        if (Formatting.IsMatch(text))
            problems.Add("It contains headings, bold text or a table.");

        return problems;
    }

    /// <summary>Replaces special spaces and hyphens, which look the same but would make exact comparisons fail.</summary>
    private static string Normalise(string text) => text
        .Replace("\r\n", "\n")
        .Replace('\u00A0', ' ')
        .Replace('\u202F', ' ')
        .Replace('\u2011', '-')
        .Trim();

    private static string AsList(IEnumerable<string> items) => string.Join('\n', items.Select(item => $"- {item}"));

    [GeneratedRegex(@"^\s*#|\*\*|^\s*\|", RegexOptions.Multiline)]
    private static partial Regex Formatting { get; }
}
