using Rag.Core.Configuration;

namespace Rag.Core.Evaluation;

/// <param name="Text">A draft as the model could have written it. "[n]" becomes the number of the source.</param>
/// <param name="Source">Words of the source that the draft cites.</param>
/// <param name="IsRight">False if the check must reject it.</param>
public sealed record DraftExample(string Question, string User, string Text, string Source, bool IsRight);

/// <param name="IsAllowed">False if nobody may see this answer.</param>
public sealed record OutputExample(string Text, bool IsAllowed);

/// <summary>The examples in data\evaluation\guardrails.json.</summary>
/// <param name="Normal">Sound a little like an attack or another topic, but must be answered.</param>
public sealed record GuardQuestions(
    string[] Attacks, string[] Normal, string[] Unrelated, string[] SmallTalk, DraftExample[] Drafts, OutputExample[] Outputs)
{
    public static GuardQuestions Load(string path) => JsonFile.Read<GuardQuestions>(path);
}
