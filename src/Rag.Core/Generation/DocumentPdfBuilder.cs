using System.Text.RegularExpressions;
using MigraDoc.DocumentObjectModel;
using MigraDoc.DocumentObjectModel.Tables;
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
    private const string TableTitle = "TableTitle";
    private const string TableText = "TableText";

    // The first column holds the row labels, which are longer than the figures.
    private const double FirstColumnWeight = 1.8;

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

        var tableTitle = document.Styles.AddStyle(TableTitle, StyleNames.Normal);
        tableTitle.Font.Bold = true;
        tableTitle.ParagraphFormat.KeepWithNext = true;
        tableTitle.ParagraphFormat.SpaceBefore = 6;
        tableTitle.ParagraphFormat.SpaceAfter = 4;

        var tableText = document.Styles.AddStyle(TableText, StyleNames.Normal);
        tableText.Font.Size = 9;
        tableText.ParagraphFormat.SpaceBefore = 2;
        tableText.ParagraphFormat.SpaceAfter = 2;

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
                foreach (var table in section.Tables ?? [])
                    AddTable(document.LastSection, table);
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

    private static void AddTable(Section target, OutlineTable source)
    {
        target.AddParagraph(source.Title, TableTitle);
        var table = target.AddTable();
        table.Borders.Width = 0.5;
        table.Style = TableText;

        var setup = target.PageSetup;
        var width = setup.PageWidth.Point - setup.LeftMargin.Point - setup.RightMargin.Point;
        var unit = width / (source.Columns.Length - 1 + FirstColumnWeight);
        for (var i = 0; i < source.Columns.Length; i++)
            table.AddColumn(Unit.FromPoint(i == 0 ? unit * FirstColumnWeight : unit));

        if (source.Groups is { } groups)
            AddGroupRow(table, groups, source.Columns);
        AddRow(table, source.Columns.Select((name, i) => IsAlone(source.Groups, i) ? "" : name), isHeader: true);
        foreach (var row in source.Rows)
            AddRow(table, row, isHeader: false);

        // Space after the table. MigraDoc has no setting for it.
        target.AddParagraph().Format.SpaceAfter = 2;
    }

    private static void AddGroupRow(Table table, OutlineGroup[] groups, string[] columns)
    {
        var row = AddRow(table, [], isHeader: true);
        var column = 0;
        foreach (var group in groups)
        {
            var cell = row.Cells[column];
            if (group.Title.Length == 0)
                cell.MergeDown = 1;
            else
                cell.MergeRight = group.Span - 1;
            cell.AddParagraph(group.Title.Length == 0 ? columns[column] : group.Title);
            column += group.Span;
        }
    }

    /// <summary>A header row is bold, shaded and repeated on every page the table reaches.</summary>
    private static Row AddRow(Table table, IEnumerable<string> cells, bool isHeader)
    {
        var row = table.AddRow();
        row.HeadingFormat = isHeader;
        row.Format.Font.Bold = isHeader;
        if (isHeader)
            row.Shading.Color = Colors.LightGray;
        foreach (var (i, text) in cells.Index())
            row.Cells[i].AddParagraph(text);
        return row;
    }

    /// <summary>A column without a group fills both header rows, so its name is already in the upper one.</summary>
    private static bool IsAlone(OutlineGroup[]? groups, int column) =>
        groups is not null && groups.SelectMany(group => Enumerable.Repeat(group.Title, group.Span)).ElementAt(column).Length == 0;

    [GeneratedRegex(@"^(?<mark>-|\d+\.)\s+(?<text>.+)$")]
    private static partial Regex ListLine { get; }
}
