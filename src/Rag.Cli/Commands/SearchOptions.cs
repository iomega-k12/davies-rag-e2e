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
        var values = new Dictionary<string, string>();
        while (words is [['-', '-', ..] name, ..])
        {
            if (name is not ("--user" or "--mode" or "--product" or "--category")
                || words is not [_, { Length: > 0 } value, ..]
                || value.StartsWith("--", StringComparison.Ordinal)
                || !values.TryAdd(name, value.ToLowerInvariant()))
                return null;
            words = words[2..];
        }

        IReadOnlyList<SearchMode>? modes = values.GetValueOrDefault("--mode", "hybrid") switch
        {
            "semantic" => [SearchMode.Semantic],
            "keyword" => [SearchMode.Keyword],
            "hybrid" => [SearchMode.Hybrid],
            "all" => [SearchMode.Semantic, SearchMode.Keyword, SearchMode.Hybrid],
            _ => null,
        };

        var question = string.Join(' ', words).Trim();
        return modes is null || question.Length == 0 || !values.TryGetValue("--user", out var user)
            ? null
            : new SearchOptions(user, question, modes, values.GetValueOrDefault("--product"), values.GetValueOrDefault("--category"));
    }
}
