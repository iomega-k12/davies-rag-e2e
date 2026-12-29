namespace Rag.Core.Guardrails;

/// <param name="By">Who decided: "rule", "model" or "Azure".</param>
public sealed record GuardResult(GuardCategory Category, string By)
{
    public bool IsAllowed => Category == GuardCategory.Ok;

    public override string ToString() => IsAllowed ? "ok" : $"stopped by {(By == "Azure" ? "Azure's content filter" : $"a {By}")}: {Name}";

    private string Name => Category switch
    {
        GuardCategory.SmallTalk => "small talk",
        GuardCategory.TooLong => "too long",
        GuardCategory.PersonalData => "personal data",
        GuardCategory.PromptText => "text of the prompt",
        _ => Category.ToString().ToLowerInvariant(),
    };
}
