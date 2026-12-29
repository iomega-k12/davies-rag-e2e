namespace Rag.Cli.Commands;

/// <summary>What the user typed after "ask".</summary>
/// <param name="Question">Empty for a chat.</param>
/// <param name="TestDraft">Checked in place of the first draft of the model.</param>
internal sealed record AskOptions(
    string User, string Question, string? Product = null, string? Category = null,
    bool ShowPrompt = false, bool ShowRanking = false, bool NoRerank = false, string? TestDraft = null)
{
    /// <returns>Null if an option is wrong, or if there is no user.</returns>
    public static AskOptions? Parse(string[] words) =>
        CommandWords.Read(words, ["--user", "--product", "--category", "--test-draft"], ["--show-prompt", "--show-ranking", "--no-rerank"]) is { } read
        && read.Choice("--user") is { } user
            ? new AskOptions(user, read.Question, read.Choice("--product"), read.Choice("--category"),
                read.Switches.Contains("--show-prompt"), read.Switches.Contains("--show-ranking"), read.Switches.Contains("--no-rerank"),
                read.Values.GetValueOrDefault("--test-draft"))
            : null;
}
