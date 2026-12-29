namespace Rag.Api.Chats;

/// <summary>Something that happens while a message is answered.</summary>
/// <param name="Name">One of the names below.</param>
/// <param name="Data">Sent as JSON.</param>
internal sealed record ChatEvent(string Name, object Data)
{
    public const string Step = "step";
    public const string Tool = "tool";
    public const string Text = "text";
    public const string Sources = "sources";
    public const string Cards = "cards";
    public const string Done = "done";
    public const string Error = "error";
}

/// <param name="Text">A piece to add to the answer.</param>
public sealed record TextData(string Text);

public sealed record DoneData(ChatSummary Chat, string Status, bool FromCache);

public sealed record ErrorData(string Message);
