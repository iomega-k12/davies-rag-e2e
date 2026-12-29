namespace Rag.Cli.Commands;

/// <summary>Splits what the user typed into options and a question. The options come first, in any order.</summary>
internal sealed record CommandWords(IReadOnlyDictionary<string, string> Values, IReadOnlySet<string> Switches, string Question)
{
    /// <summary>For options with fixed words. "US" and "us" are the same.</summary>
    public string? Choice(string name) => Values.GetValueOrDefault(name)?.ToLowerInvariant();

    /// <param name="valued">Options followed by a value, such as --user.</param>
    /// <param name="switches">Options that stand alone, such as --show-prompt.</param>
    /// <returns>Null if an option is unknown or repeated, or if its value is missing.</returns>
    public static CommandWords? Read(string[] words, string[] valued, string[] switches)
    {
        var values = new Dictionary<string, string>();
        var found = new HashSet<string>();
        while (words is [['-', '-', ..] name, ..])
        {
            if (switches.Contains(name))
            {
                if (!found.Add(name))
                    return null;
                words = words[1..];
                continue;
            }

            if (!valued.Contains(name)
                || words is not [_, { Length: > 0 } value, ..]
                || value.StartsWith("--", StringComparison.Ordinal)
                || !values.TryAdd(name, value))
                return null;
            words = words[2..];
        }
        return new CommandWords(values, found, string.Join(' ', words).Trim());
    }
}
