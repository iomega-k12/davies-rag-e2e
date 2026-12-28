using Rag.Core.Search;

namespace Rag.Cli.Commands;

/// <summary>What the user typed after "search".</summary>
internal sealed record SearchOptions(
    string User, string Question, IReadOnlyList<SearchMode> Modes, string? Product = null, string? Category = null)
{
    /// <summary>Reads the options, which come before the question in any order.</summary>
    /// <returns>Null if an option is unknown or repeated, or if there is no user or question.</returns>
    public static SearchOptions? Parse(string[] words)
    {
        if (CommandWords.Read(words, ["--user", "--mode", "--product", "--category"], switches: []) is not { Question.Length: > 0 } read)
            return null;

        var values = read.Values;
        IReadOnlyList<SearchMode>? modes = values.GetValueOrDefault("--mode", "hybrid") switch
        {
            "semantic" => [SearchMode.Semantic],
            "keyword" => [SearchMode.Keyword],
            "hybrid" => [SearchMode.Hybrid],
            "all" => [SearchMode.Semantic, SearchMode.Keyword, SearchMode.Hybrid],
            _ => null,
        };

        return modes is null || !values.TryGetValue("--user", out var user)
            ? null
            : new SearchOptions(user, read.Question, modes, values.GetValueOrDefault("--product"), values.GetValueOrDefault("--category"));
    }
}
