using System.Text.RegularExpressions;
using Microsoft.Extensions.AI;

namespace Rag.Core.WebSearch;

/// <summary>The user's wish to search online. Only the user can start it, never a model.</summary>
/// <param name="Question">Complete without the chat before it.</param>
/// <param name="ChatWords">Words that only the assistant used in the chat. They can come from a document or a customer record, so they aren't sent.</param>
public sealed partial record WebSearchRequest(string Question, IReadOnlySet<string> ChatWords)
{
    /// <summary>"Search online for ..." asks for it. "Can I report a claim online?" doesn't.</summary>
    public static bool IsAsked(string question) => Asked.IsMatch(question);

    /// <param name="question">What the user typed.</param>
    /// <param name="complete">The same after the planner made it complete.</param>
    /// <returns>Null if the user didn't ask for an online search.</returns>
    public static WebSearchRequest? Create(string question, string complete, IReadOnlyList<ChatMessage> history)
    {
        if (!IsAsked(question))
            return null;

        var typed = Words([question, .. history.Where(message => message.Role == ChatRole.User).Select(message => message.Text)]);
        var other = Words(history.Where(message => message.Role != ChatRole.User).Select(message => message.Text));
        other.ExceptWith(typed);
        return new WebSearchRequest(complete, other);
    }

    /// <summary>Words such as "the" say nothing, so short ones are left out. Numbers always count.</summary>
    private static HashSet<string> Words(IEnumerable<string> texts) =>
        texts.SelectMany(text => Word.Matches(text)).Select(match => match.Value)
            .Where(word => word.Length > 3 || word.Any(char.IsAsciiDigit)).ToHashSet(StringComparer.OrdinalIgnoreCase);

    [GeneratedRegex(@"[\p{L}\p{N}]+")]
    internal static partial Regex Word { get; }

    [GeneratedRegex(
        """
        \b(online|web|internet)[ ]search\b
        |\bsearch(ing)?[ ](on[ ]|in[ ])?(the[ ])?(online|web|internet)\b
        |(^|[.,;:!?]\s*|\b(please|and|also|then)[ ])(search|look|find|check)\b[^.?!]{1,80}\b(online|(on|in)[ ]the[ ](web|internet))\b
        |\b(look|check)[ ]((it|this|that)[ ])?(up[ ])?(online|(on|in)[ ]the[ ](web|internet))\b
        |\bgoogle[ ](it|for|this|that)\b
        |\baccording[ ]to[ ]the[ ](web|internet)\b
        """, RegexOptions.IgnoreCase | RegexOptions.IgnorePatternWhitespace)]
    private static partial Regex Asked { get; }
}
