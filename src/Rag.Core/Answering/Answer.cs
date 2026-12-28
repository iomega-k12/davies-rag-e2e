namespace Rag.Core.Answering;

/// <summary>What the user gets.</summary>
/// <param name="Answered">False if there is no reliable answer. The text then says so.</param>
/// <param name="Sources">Only the sources that the text cites.</param>
public sealed record Answer(bool Answered, string Text, IReadOnlyList<Source> Sources)
{
    /// <summary>The same text whether nothing exists or the user may not see it. A difference would reveal hidden documents.</summary>
    public const string NotFound = "I couldn't find a reliable answer to that.";

    public static Answer Declined { get; } = new(false, NotFound, []);
}
