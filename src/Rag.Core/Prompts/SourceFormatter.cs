using System.Text;
using Rag.Core.Answering;

namespace Rag.Core.Prompts;

/// <summary>Writes the sources into the prompt, each between clear markers.</summary>
/// <remarks>The markers help the model tell data from instructions. They lower the risk of prompt injection, but don't remove it.</remarks>
internal static class SourceFormatter
{
    public static string Format(IReadOnlyList<Source> sources)
    {
        var text = new StringBuilder();
        foreach (var source in sources)
        {
            var chunk = source.Chunk;
            text.Append($"<source number=\"{source.Number}\" document=\"{chunk.Title}\" region=\"{chunk.Region}\" page=\"{chunk.Page}\" section=\"{chunk.Section}\">\n");
            text.Append(RemoveMarkers(chunk.Text).Trim());
            text.Append("\n</source>\n\n");
        }
        return text.ToString().TrimEnd();
    }

    /// <summary>A document must not be able to end its own source and start a new one.</summary>
    private static string RemoveMarkers(string text) => text
        .Replace("<source", "(source", StringComparison.OrdinalIgnoreCase)
        .Replace("</source", "(/source", StringComparison.OrdinalIgnoreCase);
}
