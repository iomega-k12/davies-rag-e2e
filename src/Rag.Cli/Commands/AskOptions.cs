namespace Rag.Cli.Commands;

/// <summary>What the user typed after "ask".</summary>
/// <param name="Question">Empty for a chat.</param>
/// <param name="TestDraft">Checked in place of the first draft of the model.</param>
internal sealed record AskOptions(
    string User, string Question, string? Product = null, string? Category = null,
    bool ShowPrompt = false, bool ShowRanking = false, bool NoRerank = false, string? TestDraft = null, bool NoCache = false, bool NoWeb = false)
{
    /// <summary>The other options show or change steps that a stored answer skips. A test answer must not be stored either.</summary>
    public bool UsesCache => !NoCache && !NoRerank && !ShowPrompt && !ShowRanking && TestDraft is null;

    /// <returns>Null if an option is wrong, or if there is no user.</returns>
    public static AskOptions? Parse(string[] words) =>
        CommandWords.Read(words, ["--user", "--product", "--category", "--test-draft"], ["--show-prompt", "--show-ranking", "--no-rerank", "--no-cache", "--no-web"]) is { } read
        && read.Choice("--user") is { } user
            ? new AskOptions(user, read.Question, read.Choice("--product"), read.Choice("--category"),
                read.Switches.Contains("--show-prompt"), read.Switches.Contains("--show-ranking"), read.Switches.Contains("--no-rerank"),
                read.Values.GetValueOrDefault("--test-draft"), read.Switches.Contains("--no-cache"), read.Switches.Contains("--no-web"))
            : null;
}
