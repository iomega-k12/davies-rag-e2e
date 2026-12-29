using System.ComponentModel;

namespace Rag.Core.Guardrails;

/// <summary>What the checking model returns: every claim of the answer, and what its source says about it.</summary>
public sealed record ClaimList(Claim[] Claims);

public sealed record Claim(
    [property: Description("The claim in a few words, with its amounts and codes")] string Text,
    [property: Description("The words of the source about exactly this, copied with all amounts and codes. Empty if no source says anything")] string Evidence,
    [property: Description("The number of the source that the evidence is from, or 0")] int Source,
    [property: Description("True only if the evidence says the same as the claim, about the same thing")] bool IsSupported);
