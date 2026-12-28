using Qdrant.Client;
using Rag.Core.Configuration;
using Rag.Core.Embeddings;
using Rag.Core.Search;

namespace Rag.Cli.Commands;

/// <summary>Shows the chunks closest to a question.</summary>
internal static class SearchCommand
{
    // The only folder so far. Slice 3 chooses the collections from the user's access.
    private const string Folder = "us-policies";
    private const int WordsShown = 60;

    public static async Task<int> RunAsync(Settings settings, FolderRules rules, QdrantClient qdrant, string question)
    {
        await qdrant.HealthAsync();
        var search = new SearchService(qdrant, new Embedder(settings));
        var results = await search.SearchAsync(rules.Get(Folder).Collection, question);

        if (results.Count == 0)
        {
            Console.WriteLine($"No relevant results for: {question}");
            return 0;
        }

        Console.WriteLine($"Closest chunks to: {question}");
        foreach (var result in results)
        {
            Console.WriteLine($"\n  score {result.Score:0.000} | {result.Title} | page {result.Page} | {result.Section}");
            Console.WriteLine($"  {Shorten(result.Text)}");
        }
        return 0;
    }

    /// <summary>The headings are already shown above the text, so only the body is printed.</summary>
    private static string Shorten(string text)
    {
        var body = text[(text.IndexOf("\n\n", StringComparison.Ordinal) + 1)..];
        var words = body.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries);
        return string.Join(' ', words.Take(WordsShown)) + (words.Length > WordsShown ? " ..." : "");
    }
}
