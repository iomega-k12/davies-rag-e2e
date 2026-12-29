namespace Rag.Core.Answering;

/// <param name="Text">Exactly what the model wrote.</param>
/// <param name="Draft">Null if the text can't be read as a draft.</param>
public sealed record WrittenDraft(string Text, AnswerDraft? Draft)
{
    /// <summary>Results of tools that the writer used, numbered after the prepared sources. They are checked like any other source.</summary>
    public IReadOnlyList<Source> ToolSources { get; init; } = [];
}
