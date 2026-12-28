using Qdrant.Client;
using Rag.Core.Configuration;
using Rag.Core.Embeddings;
using Rag.Core.Search;

namespace Rag.Cli.Commands;

/// <summary>Shows the chunks that best match a question.</summary>
internal static class SearchCommand
{
    // The only folder so far. Slice 3 chooses the collections from the user's access.
    private const string Folder = "us-policies";
    private const int WordsShown = 60;

    public static async Task<int> RunAsync(Settings settings, FolderRules rules, QdrantClient qdrant, SearchOptions options)
    {
        await qdrant.HealthAsync();
        var search = new SearchService(qdrant, new Embedder(settings));
        var collection = rules.Get(Folder).Collection;

        Console.WriteLine($"Question: {options.Question}");
        foreach (var mode in options.Modes)
        {
            var results = await search.SearchAsync(collection, options.Question, mode);
            // Several lists are easier to compare without the text.
            Show(mode, results, withText: options.Modes.Count == 1);
        }
        return 0;
    }

    private static void Show(SearchMode mode, IReadOnlyList<SearchResult> results, bool withText)
    {
        Console.WriteLine($"\n===== {mode} =====");
        if (results.Count == 0)
            Console.WriteLine("  No relevant results");

        // Hybrid scores are small and close together, so they need another digit.
        var format = mode == SearchMode.Hybrid ? "0.0000" : "0.000";
        foreach (var result in results)
        {
            Console.WriteLine($"  score {result.Score.ToString(format)} | {result.Title} | page {result.Page} | {result.Section}");
            if (withText)
                Console.WriteLine($"  {Shorten(result.Text)}\n");
        }
    }

    /// <summary>The headings are already shown above the text, so only the body is printed.</summary>
    private static string Shorten(string text)
    {
        var body = text[(text.IndexOf("\n\n", StringComparison.Ordinal) + 1)..];
        var words = body.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries);
        return string.Join(' ', words.Take(WordsShown)) + (words.Length > WordsShown ? " ..." : "");
    }
}
