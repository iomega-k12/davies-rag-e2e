using System.Text;
using System.Text.RegularExpressions;
using Microsoft.Extensions.AI;
using Rag.Core.Models;
using Rag.Core.Prompts;
using Rag.Core.Search;

namespace Rag.Core.Context;

/// <summary>Shortens chunks to the sentences that matter for the question.</summary>
/// <remarks>The model only names sentence numbers, and code copies the sentences. So nothing can be reworded or made up.</remarks>
public sealed partial class ContextCompressor(IChatClient model)
{
    private const string Gap = " [...] ";

    private readonly PromptTemplate _template = PromptTemplate.Load("compress");

    /// <returns>The shortened chunks in the same order. Tables, and chunks without a useful sentence, are left out.</returns>
    public async Task<IReadOnlyList<SearchResult>> ShortenAsync(string question, IReadOnlyList<SearchResult> chunks, CancellationToken cancel = default)
    {
        // Rows of a table mean nothing without their column names.
        var parts = chunks.Where(chunk => chunk.ChunkStrategy != "table").Select(chunk => (Chunk: chunk, Sentences: Split(chunk.Text))).ToList();
        if (parts.Count == 0)
            return [];

        var text = new StringBuilder();
        var number = 0;
        foreach (var (chunk, sentences) in parts)
        {
            text.Append($"## {chunk.Title}, {chunk.Section}\n");
            foreach (var sentence in sentences)
                text.Append($"{++number}: {sentence}\n");
        }

        HashSet<int> keep;
        try
        {
            var prompt = _template.Fill(new Dictionary<string, string> { ["question"] = question, ["sentences"] = text.ToString() });
            var response = await model.GetResponseAsync<SentenceChoice>(prompt, JsonReply.Options, cancellationToken: cancel);
            if (!response.TryGetResult(out var choice) || choice?.Keep is null)
                return [];
            keep = [.. choice.Keep];
        }
        catch (Exception) when (!cancel.IsCancellationRequested)
        {
            // Then the weaker chunks are left out, as without a compressor.
            return [];
        }

        var asked = ExactValues.Find(question);
        var shortened = new List<SearchResult>();
        number = 0;
        foreach (var (chunk, sentences) in parts)
        {
            // Whatever the model says: a sentence with a code or an amount from the question stays.
            var kept = sentences.Select(sentence => keep.Contains(++number) || ExactValues.Find(sentence).Overlaps(asked)).ToList();
            if (kept.Contains(true))
                shortened.Add(chunk with { Text = Join(sentences, kept) });
        }
        return shortened;
    }

    internal static IReadOnlyList<string> Split(string text) =>
        [.. SentenceEnd.Split(text).Select(sentence => sentence.Trim()).Where(sentence => sentence.Length > 0)];

    /// <summary>Marks what was left out, so that the text doesn't look complete.</summary>
    private static string Join(IReadOnlyList<string> sentences, IReadOnlyList<bool> kept)
    {
        var text = new StringBuilder();
        for (var i = 0; i < sentences.Count; i++)
        {
            if (kept[i])
                text.Append(i > 0 && kept[i - 1] ? " " : i > 0 ? Gap : "").Append(sentences[i]);
        }
        if (!kept[^1])
            text.Append(Gap.TrimEnd());
        return text.ToString().Trim();
    }

    [GeneratedRegex(@"(?<=[.!?])\s+(?=[A-Z0-9“""•-])|\n+")]
    private static partial Regex SentenceEnd { get; }
}
