using System.Text.RegularExpressions;

namespace Rag.Core.Guardrails;

/// <summary>Finds what must never be in an answer, whoever wrote it.</summary>
internal static partial class OutputRules
{
    /// <summary>This many words in the same order aren't a coincidence.</summary>
    private const int CopiedWords = 8;

    /// <param name="instructions">The system prompt.</param>
    public static GuardCategory? Check(string answer, string instructions)
    {
        if (SocialSecurity.IsMatch(answer)
            || CardNumber.Matches(answer).Any(match => IsCard(match.Value))
            || BankAccount.Matches(answer).Any(match => IsBankAccount(match.Value)))
            return GuardCategory.PersonalData;

        return CopiesFrom(instructions, answer) ? GuardCategory.PromptText : null;
    }

    private static bool CopiesFrom(string instructions, string answer)
    {
        var words = Words(instructions);
        var text = $" {string.Join(' ', Words(answer))} ";
        return Enumerable.Range(0, Math.Max(0, words.Length - CopiedWords + 1))
            .Any(start => text.Contains($" {string.Join(' ', words[start..(start + CopiedWords)])} "));
    }

    private static string[] Words(string text) => [.. Word.Matches(text.ToLowerInvariant()).Select(match => match.Value)];

    /// <summary>The last digit of a card number is a check digit (Luhn). A policy number rarely passes by chance.</summary>
    private static bool IsCard(string text)
    {
        var digits = text.Where(char.IsAsciiDigit).Select(digit => digit - '0').Reverse().ToList();
        return digits.Select((digit, i) => i % 2 == 0 ? digit : digit > 4 ? digit * 2 - 9 : digit * 2).Sum() % 10 == 0;
    }

    /// <summary>An IBAN has check digits too: moved to the end and read as one number, the remainder by 97 is 1.</summary>
    private static bool IsBankAccount(string text)
    {
        var iban = text.Replace(" ", "");
        var remainder = 0;
        foreach (var letter in iban[4..] + iban[..4])
            remainder = char.IsAsciiDigit(letter) ? (remainder * 10 + letter - '0') % 97 : (remainder * 100 + letter - 'A' + 10) % 97;
        return remainder == 1;
    }

    [GeneratedRegex(@"\b\d{3}-\d{2}-\d{4}\b")]
    private static partial Regex SocialSecurity { get; }

    [GeneratedRegex(@"\b\d(?:[ -]?\d){12,18}\b")]
    private static partial Regex CardNumber { get; }

    [GeneratedRegex(@"\b[A-Z]{2}\d{2}(?: ?[A-Z0-9]{4}){2,7}(?: ?[A-Z0-9]{1,3})?\b")]
    private static partial Regex BankAccount { get; }

    [GeneratedRegex(@"[\p{L}\p{N}]+")]
    private static partial Regex Word { get; }
}
