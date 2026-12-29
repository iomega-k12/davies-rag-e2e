namespace Rag.Core.Guardrails;

/// <summary>What a guard decided. Only this is shown in the steps or logged, never the text that was checked.</summary>
public enum GuardCategory
{
    Ok,
    SmallTalk,
    Unrelated,
    Attack,
    TooLong,
    PersonalData,
    PromptText,
    Harmful,
}
