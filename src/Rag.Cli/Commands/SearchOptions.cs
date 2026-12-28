using Rag.Core.Search;

namespace Rag.Cli.Commands;

/// <summary>What the user typed after "search".</summary>
internal sealed record SearchOptions(string Question, IReadOnlyList<SearchMode> Modes)
{
    /// <returns>Null if the mode is unknown or there is no question.</returns>
    public static SearchOptions? Parse(string[] words)
    {
        IReadOnlyList<SearchMode>? modes = [SearchMode.Hybrid];
        if (words is ["--mode", ..])
        {
            modes = words.ElementAtOrDefault(1)?.ToLowerInvariant() switch
            {
                "semantic" => [SearchMode.Semantic],
                "keyword" => [SearchMode.Keyword],
                "hybrid" => [SearchMode.Hybrid],
                "all" => [SearchMode.Semantic, SearchMode.Keyword, SearchMode.Hybrid],
                _ => null,
            };
            words = [.. words.Skip(2)];
        }

        var question = string.Join(' ', words).Trim();
        return modes is null || question.Length == 0 ? null : new SearchOptions(question, modes);
    }
}
