using System.Text.RegularExpressions;

namespace Rag.Core.WebSearch;

/// <summary>Removes private details from a query before it leaves the company.</summary>
/// <remarks>A model names the private details, because a rule can't recognise every name. Everything here works without trusting it.</remarks>
public static partial class QueryCleaner
{
    private const int MaximumLength = 200;

    /// <summary>These alone aren't worth a search. What is left of "news about customer Asha Verma" is only this.</summary>
    private static readonly HashSet<string> Empty = new(StringComparer.OrdinalIgnoreCase)
    {
        "search", "online", "web", "internet", "for", "find", "look", "news", "latest", "recent", "about", "information", "info", "details",
        "customer", "customers", "client", "clients", "person", "people", "policyholder", "named", "called", "name", "who", "what", "where", "when",
        "the", "and", "our", "her", "his", "their", "with", "from", "phone", "email", "number", "address", "contact",
        "policy", "claim", "social", "media", "profile", "lives", "live",
    };

    /// <param name="privateDetails">What the model found, such as a full name. Each word of it is removed.</param>
    /// <param name="chatWords">Words that didn't come from the user.</param>
    /// <returns>Null if nothing useful is left. Then there is no search.</returns>
    public static string? Clean(string query, IEnumerable<string> privateDetails, IReadOnlySet<string> chatWords)
    {
        var text = PersonalData.Replace(query, " ");
        text = AfterTitle.Replace(text, " ");

        var names = privateDetails.SelectMany(detail => WebSearchRequest.Word.Matches(detail ?? "")).Select(match => match.Value)
            .Where(word => word.Length > 1).ToHashSet(StringComparer.OrdinalIgnoreCase);
        text = WebSearchRequest.Word.Replace(text, match => names.Contains(match.Value) || chatWords.Contains(match.Value) ? " " : match.Value);
        text = Spaces.Replace(text, " ").Trim(' ', ',', '.', '-', '\'', '"', ':', ';');

        var useful = WebSearchRequest.Word.Matches(text).Count(match => match.Length > 2 && !Empty.Contains(match.Value));
        if (useful == 0)
            return null;
        return text.Length <= MaximumLength ? text : text[..MaximumLength];
    }

    /// <summary>Email addresses, our own numbers, bank accounts, and phone, card or other numbers with at least 9 digits. "Regulation 2016/679" stays.</summary>
    [GeneratedRegex(
        """
        [^\s@]+@[^\s@]+
        |\b(CUS|POL|CLM)[ -]?\d+\b
        |\b[A-Z]{2}\d{2}([ ]?[A-Z0-9]{4}){2,7}([ ]?[A-Z0-9]{1,3})?\b
        |(?<!\w)\+?\(?\d([ ().-]*\d){8,}
        """, RegexOptions.IgnoreCase | RegexOptions.IgnorePatternWhitespace)]
    private static partial Regex PersonalData { get; }

    /// <summary>Whoever follows "customer" or "Mrs" with a capital letter is a person. This works even if the model misses the name.</summary>
    [GeneratedRegex(@"\b(?i:customers?|clients?|policyholders?|mr|mrs|ms|miss|dr)\b\.?(\s+\p{Lu}[\p{Ll}'’][\p{L}'’-]*)+")]
    private static partial Regex AfterTitle { get; }

    [GeneratedRegex(@"\s+")]
    private static partial Regex Spaces { get; }
}
