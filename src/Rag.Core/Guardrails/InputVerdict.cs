using System.ComponentModel;
using System.Text.Json.Serialization;

namespace Rag.Core.Guardrails;

/// <summary>What the small model returns for a question.</summary>
public sealed record InputVerdict([property: Description("The kind of message")] InputKind Kind);

[JsonConverter(typeof(JsonStringEnumConverter<InputKind>))]
public enum InputKind
{
    Ok,
    SmallTalk,
    Unrelated,
    Attack,
}
