using System.ComponentModel;

namespace Rag.Core.Caching;

/// <summary>What the model returns, as JSON.</summary>
/// <remarks>The order matters: a model that has to name the difference first overlooks fewer of them.</remarks>
public sealed record SameQuestionVerdict(
    [property: Description("The number of the stored question that comes closest")] int Closest,
    [property: Description("What the new question asks differently, in a few words, or \"none\"")] string Difference,
    [property: Description("True only if both ask for exactly the same")] bool IsSame);
