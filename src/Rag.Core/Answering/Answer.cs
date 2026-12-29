using Rag.Core.Guardrails;

namespace Rag.Core.Answering;

/// <summary>What the user gets.</summary>
/// <param name="Answered">False if there is no reliable answer. The text then says so.</param>
/// <param name="Sources">The sources that the text cites. If a draft failed its checks, the closest ones, so the user can read them.</param>
public sealed record Answer(bool Answered, string Text, IReadOnlyList<Source> Sources)
{
    /// <summary>The same text whether nothing exists or the user may not see it. A difference would reveal hidden documents.</summary>
    public const string NotFound = "I couldn't find a reliable answer to that.";

    public static Answer Declined { get; } = new(false, NotFound, []);

    /// <summary>For everybody who can ask for an online search. Nothing goes online unless the user says so.</summary>
    public static Answer DeclinedWithHint { get; } = Declined with { Text = $"{NotFound} You can ask me to search online." };

    /// <summary>The user asked to change customer records. Saying so is more useful than "not found".</summary>
    public static Answer ReadOnly { get; } = new(false, "I can only read the customer database. I can't change anything in it, and nothing was changed.", []);

    /// <summary>True if a guard stopped the question or the answer. Then it isn't kept in the chat either.</summary>
    public bool IsStopped { get; init; }

    /// <summary>True if the answer was written for an earlier question with the same meaning.</summary>
    public bool FromCache { get; init; }

    /// <summary>Short on purpose. Saying which rule matched would help an attacker.</summary>
    public static Answer For(GuardCategory category) => new(false, category switch
    {
        GuardCategory.SmallTalk => "I answer questions about insurance, such as cover, limits, deductibles and claims. What would you like to know?",
        GuardCategory.Unrelated => "I can only help with questions about insurance.",
        GuardCategory.TooLong => "Your question is too long. Please ask it in fewer words.",
        _ => "I can't help with that request.",
    }, []) { IsStopped = true };
}
