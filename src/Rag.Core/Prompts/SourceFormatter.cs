using System.Text;
using System.Text.RegularExpressions;
using Rag.Core.Answering;

namespace Rag.Core.Prompts;

/// <summary>Writes the sources into the prompt, each between clear markers.</summary>
/// <remarks>The markers help the model tell data from instructions. They lower the risk of prompt injection, but don't remove it.</remarks>
internal static partial class SourceFormatter
{
    public static string Format(IReadOnlyList<Source> sources)
    {
        var text = new StringBuilder();
        foreach (var source in sources)
        {
            var chunk = source.Chunk;
            if (chunk.IsFromWeb)
            {
                // Someone outside wrote all of this, the title too.
                text.Append($"<source number=\"{source.Number}\" website=\"{Attribute.Replace(chunk.Section, "'")}\" title=\"{Attribute.Replace(chunk.Title, "'")}\">\n{RemoveMarkers(chunk.Text).Trim()}\n</source>\n\n");
                continue;
            }

            // Rows from the database and results of tools have neither a page nor a region. Their section can quote the user, so quotes and brackets are removed.
            text.Append(chunk.IsFromDatabase || chunk.IsFromTool
                ? $"<source number=\"{source.Number}\" document=\"{chunk.Title}\" section=\"{Attribute.Replace(chunk.Section, "'")}\">\n"
                : $"<source number=\"{source.Number}\" document=\"{chunk.Title}\" region=\"{chunk.Region}\" page=\"{chunk.Page}\" section=\"{chunk.Section}\">\n");
            text.Append(RemoveMarkers(chunk.Text).Trim());
            text.Append("\n</source>\n\n");
        }
        return text.ToString().TrimEnd();
    }

    [GeneratedRegex("[\"<>]")]
    private static partial Regex Attribute { get; }

    /// <summary>A document must not be able to end its own source and start a new one.</summary>
    private static string RemoveMarkers(string text) => text
        .Replace("<source", "(source", StringComparison.OrdinalIgnoreCase)
        .Replace("</source", "(/source", StringComparison.OrdinalIgnoreCase);
}
