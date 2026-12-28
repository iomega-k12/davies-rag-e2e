namespace Rag.Cli.Commands;

/// <summary>What the user typed after "ask".</summary>
/// <param name="Question">Empty for a chat.</param>
internal sealed record AskOptions(string User, string Question, string? Product = null, string? Category = null, bool ShowPrompt = false)
{
    /// <returns>Null if an option is wrong, or if there is no user.</returns>
    public static AskOptions? Parse(string[] words) =>
        CommandWords.Read(words, ["--user", "--product", "--category"], ["--show-prompt"]) is { } read
        && read.Values.TryGetValue("--user", out var user)
            ? new AskOptions(user, read.Question, read.Values.GetValueOrDefault("--product"),
                read.Values.GetValueOrDefault("--category"), read.Switches.Contains("--show-prompt"))
            : null;
}
