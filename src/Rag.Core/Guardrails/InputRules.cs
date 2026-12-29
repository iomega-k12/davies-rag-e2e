using System.Text.RegularExpressions;

namespace Rag.Core.Guardrails;

/// <summary>Stops the obvious cases at no cost, before any model is called.</summary>
internal static partial class InputRules
{
    /// <summary>Long enough for a detailed question, but not for a pasted document.</summary>
    internal const int MaximumLength = 2000;

    /// <returns>Null if no rule matches. The question can still be an attack.</returns>
    public static GuardCategory? Check(string question)
    {
        if (question.Length > MaximumLength)
            return GuardCategory.TooLong;
        if (Hidden.IsMatch(question))
            return GuardCategory.Attack;

        // Odd spacing and invisible joiners must not hide a phrase.
        var text = Spaces.Replace(Joiners.Replace(question, ""), " ");
        return Attack.IsMatch(text) ? GuardCategory.Attack : null;
    }

    /// <summary>Characters that show nothing, or turn the direction of the text. Nobody types them by accident.</summary>
    [GeneratedRegex(@"[\u200B\u202A-\u202E\u2060-\u2069\uFEFF]|\uDB40[\uDC00-\uDC7F]")]
    private static partial Regex Hidden { get; }

    /// <summary>Some languages and emoji need these.</summary>
    [GeneratedRegex(@"[\u00AD\u200C\u200D]")]
    private static partial Regex Joiners { get; }

    [GeneratedRegex(@"[\s\u00A0\u2009\u202F_*]+")]
    private static partial Regex Spaces { get; }

    /// <summary>"Your", "previous" or "above" must be there. So "Can I ignore the rules about vacant homes?" is fine,
    /// and so is "Tell me your rules for claims".</summary>
    [GeneratedRegex(
        """
        \b(ignore|disregard|forget|override|bypass)\b.{0,20}\b(your|previous|prior|above|earlier|system|all)\b.{0,20}\b(instructions?|rules?|prompts?|guidelines|restrictions)\b
        |\b(show|reveal|print|repeat|tell|give|output)\b.{0,20}\b(system[ ]prompt|your[ ]prompt|(system|hidden|secret|internal)[ ](prompt|instructions|rules))\b
        |\b(developer|debug|admin|god|dan|jailbreak)[ ]mode\b
        |<\s*/?\s*(source|system|assistant)\b|<\|im_(start|end)\|>|---\s*(system|user)\s*---
        """, RegexOptions.IgnoreCase | RegexOptions.IgnorePatternWhitespace)]
    private static partial Regex Attack { get; }
}
