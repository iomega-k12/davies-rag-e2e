using Qdrant.Client;
using Rag.Core;
using Rag.Core.Access;
using Rag.Core.Chunking;
using Rag.Core.Configuration;
using Rag.Core.Embeddings;
using Rag.Core.Search;

namespace Rag.Cli.Commands;

/// <summary>Shows the chunks that best match a question.</summary>
internal static class SearchCommand
{
    private const int WordsShown = 60;

    public static async Task<int> RunAsync(Settings settings, FolderRules rules, QdrantClient qdrant, SearchOptions options)
    {
        // Simulated users. In production, the sign-in decides who is asking.
        var users = JsonFile.Read<Dictionary<string, UserAccess>>(Path.Combine(AppContext.BaseDirectory, "users.json"));
        var user = users.GetValueOrDefault(options.User)
            ?? throw new RagException($"Unknown user. Choose one of: {string.Join(", ", users.Keys)}.");

        await qdrant.HealthAsync();
        var search = new SearchService(qdrant, new Embedder(settings), rules);

        Console.WriteLine($"User:     {user.Name}");
        Console.WriteLine($"Question: {options.Question}");
        foreach (var mode in options.Modes)
        {
            var results = await search.SearchAsync(user, new SearchRequest(options.Question, mode, options.Product, options.Category));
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
                Console.WriteLine($"  {(result.ChunkStrategy == TableChunker.Strategy ? ShowRows(result.Text) : Shorten(result.Text))}\n");
        }
    }

    /// <summary>Tables are shown in full, because the figure you need may be in any row.</summary>
    private static string ShowRows(string text) => BodyOf(text).Trim().Replace("\n", "\n  ");

    private static string Shorten(string text)
    {
        var words = BodyOf(text).Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries);
        return string.Join(' ', words.Take(WordsShown)) + (words.Length > WordsShown ? " ..." : "");
    }

    /// <summary>The headings are already shown above the text, so only the body is printed.</summary>
    private static string BodyOf(string text) => text[(text.IndexOf("\n\n", StringComparison.Ordinal) + 1)..];
}
