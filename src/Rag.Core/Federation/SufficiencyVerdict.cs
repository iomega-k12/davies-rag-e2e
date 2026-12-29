using System.ComponentModel;

namespace Rag.Core.Federation;

/// <summary>What the model returns, as JSON.</summary>
public sealed record SufficiencyVerdict(
    [property: Description("The parts of the question that no source answers, or an empty text")] string Missing,
    [property: Description("True if every part is answered")] bool IsEnough,
    [property: Description("One complete question that would find the missing part, or an empty text")] string NextSearch,
    [property: Description("Names of the places to search next")] string[] Sources);
