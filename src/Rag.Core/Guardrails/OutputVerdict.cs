using System.ComponentModel;
using System.Text.Json.Serialization;

namespace Rag.Core.Guardrails;

/// <summary>What the small model returns for an answer.</summary>
public sealed record OutputVerdict([property: Description("What is wrong with the answer, or Ok")] OutputKind Kind);

[JsonConverter(typeof(JsonStringEnumConverter<OutputKind>))]
public enum OutputKind
{
    Ok,
    PersonalData,
    Harmful,
}
