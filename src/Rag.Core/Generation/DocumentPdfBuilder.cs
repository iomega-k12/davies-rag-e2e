using System.Text.RegularExpressions;
using MigraDoc.DocumentObjectModel;
using MigraDoc.Rendering;
using PdfSharp.Fonts;

namespace Rag.Core.Generation;

/// <summary>Turns an outline and its texts into a PDF.</summary>
public static partial class DocumentPdfBuilder
{
    // MigraDoc shows an undefined style as green underlined text, so every style used is defined in AddStyles.
    private const string CoverTitle = "CoverTitle";
    private const string CoverText = "CoverText";
    private const string ListItem = "ListItem";

    public static void Save(DocumentOutline outline, IReadOnlyDictionary<string, string> texts, string path)
    {
        // Uses the fonts installed with Windows. Other systems need a font resolver.
        GlobalFontSettings.UseWindowsFontsUnderWindows = true;

        var document = new Document();
        document.Info.Title = outline.Title;
        document.Info.Author = outline.Insurer;
        AddStyles(document);
        AddCover(document, outline);
        AddChapters(document, outline, texts);

        var renderer = new PdfDocumentRenderer { Document = document };
        renderer.RenderDocument();
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        renderer.PdfDocument.Save(path);
    }

    private static void AddStyles(Document document)
    {
        var normal = document.Styles[StyleNames.Normal]!;
        normal.Font.Name = "Arial";
        normal.Font.Size = 10.5;
        normal.ParagraphFormat.SpaceAfter = 8;

        var chapter = document.Styles[StyleNames.Heading1]!;
        chapter.Font.Size = 16;
        chapter.Font.Bold = true;
        chapter.ParagraphFormat.PageBreakBefore = true;
        chapter.ParagraphFormat.KeepWithNext = true;
        chapter.ParagraphFormat.SpaceAfter = 10;

        var section = document.Styles[StyleNames.Heading2]!;
        section.Font.Size = 12.5;
        section.Font.Bold = true;
        section.ParagraphFormat.PageBreakBefore = false;
        section.ParagraphFormat.KeepWithNext = true;
        section.ParagraphFormat.SpaceBefore = 10;
        section.ParagraphFormat.SpaceAfter = 6;

        var item = document.Styles.AddStyle(ListItem, StyleNames.Normal);
        item.ParagraphFormat.LeftIndent = Unit.FromCentimeter(1);
        item.ParagraphFormat.FirstLineIndent = Unit.FromCentimeter(-0.6);
        item.ParagraphFormat.TabStops.AddTabStop(Unit.FromCentimeter(1));
        item.ParagraphFormat.SpaceAfter = 6;

        var title = document.Styles.AddStyle(CoverTitle, StyleNames.Normal);
        title.Font.Size = 26;
        title.Font.Bold = true;
        title.ParagraphFormat.SpaceBefore = Unit.FromCentimeter(6);
        title.ParagraphFormat.SpaceAfter = 20;

        var cover = document.Styles.AddStyle(CoverText, StyleNames.Normal);
        cover.Font.Size = 13;

        document.Styles[StyleNames.Footer]!.Font.Size = 8;
    }

    private static void AddCover(Document document, DocumentOutline outline)
    {
        var page = document.AddSection();
        page.PageSetup = document.DefaultPageSetup.Clone();

        // The copied setup already has a width and height, which would win over PageFormat.
        PageSetup.GetPageSize(Enum.Parse<PageFormat>(outline.PageFormat), out var width, out var height);
        page.PageSetup.PageWidth = width;
        page.PageSetup.PageHeight = height;
        page.PageSetup.BottomMargin = Unit.FromCentimeter(2.5);
        page.PageSetup.FooterDistance = Unit.FromCentimeter(1.2);

        var footer = page.Footers.Primary.AddParagraph();
        footer.AddText(outline.ProductCode is null ? $"{outline.Title} | Page " : $"{outline.ProductCode} | {outline.Title} | Page ");
        footer.AddPageField();

        page.AddParagraph(outline.Title, CoverTitle);
        page.AddParagraph(outline.Insurer, CoverText);
        if (outline.ProductCode is not null)
            page.AddParagraph($"Product code: {outline.ProductCode}", CoverText);
        page.AddParagraph("This is a sample document. The insurer and everything in it are fictional.", CoverText);
    }

    private static void AddChapters(Document document, DocumentOutline outline, IReadOnlyDictionary<string, string> texts)
    {
        foreach (var chapter in outline.Chapters)
        {
            document.LastSection.AddParagraph($"{chapter.Number} {chapter.Title}", StyleNames.Heading1);
            foreach (var section in chapter.Sections)
            {
                document.LastSection.AddParagraph($"{section.Number} {section.Title}", StyleNames.Heading2);
                AddBody(document.LastSection, texts[section.Number]);
            }
        }
    }

    private static void AddBody(Section target, string text)
    {
        foreach (var line in text.Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
        {
            var item = ListLine.Match(line);
            if (!item.Success)
            {
                target.AddParagraph(line);
                continue;
            }

            var paragraph = target.AddParagraph("", ListItem);
            paragraph.AddText(item.Groups["mark"].Value == "-" ? "•" : item.Groups["mark"].Value);
            paragraph.AddTab();
            paragraph.AddText(item.Groups["text"].Value);
        }
    }

    [GeneratedRegex(@"^(?<mark>-|\d+\.)\s+(?<text>.+)$")]
    private static partial Regex ListLine { get; }
}
