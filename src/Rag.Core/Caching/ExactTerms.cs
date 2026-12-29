using System.Text.RegularExpressions;

namespace Rag.Core.Caching;

/// <summary>Finds differences that embeddings hardly notice: "HO-110" and "HO-120" have almost the same meaning for them.</summary>
internal static partial class ExactTerms
{
    /// <summary>True if nothing exact differs. The questions can still mean different things.</summary>
    public static bool Agree(string first, string second)
    {
        var (products, others) = (Products(first), Products(second));
        return Values(first).SetEquals(Values(second))
            && Regions(first).SetEquals(Regions(second))
            // Often only one of two equal questions names the product. Only a contradiction counts.
            && (products.Count == 0 || others.Count == 0 || products.SetEquals(others));
    }

    /// <summary>Codes, amounts and years, written the same way: "1500 dollars" becomes "$1500".</summary>
    private static HashSet<string> Values(string text)
    {
        text = Dollars.Replace(text, "$$$1");
        text = Euros.Replace(text, "€$1");
        return [.. Value.Matches(text).Select(match => Thousands.Replace(match.Value, "").Replace(" ", "").ToUpperInvariant())];
    }

    private static HashSet<string> Regions(string text) => [.. Region.Matches(text).Select(match => match.Value[0] is 'E' ? "EU" : "US")];

    private static HashSet<string> Products(string text) => [.. Product.Matches(text).Select(match => match.Value.ToLowerInvariant() switch
    {
        "home" or "house" => "home",
        "travel" or "trip" => "travel",
        _ => "auto",
    })];

    [GeneratedRegex(@"\b[a-z]{2,3}-\d+\b|[$€£]?\s?\d+(?:[.,]\d+)*%?", RegexOptions.IgnoreCase)]
    private static partial Regex Value { get; }

    [GeneratedRegex(@"(\d+(?:[.,]\d+)*)\s*(?:dollars?|USD)\b", RegexOptions.IgnoreCase)]
    private static partial Regex Dollars { get; }

    [GeneratedRegex(@"(\d+(?:[.,]\d+)*)\s*(?:euros?|EUR)\b", RegexOptions.IgnoreCase)]
    private static partial Regex Euros { get; }

    [GeneratedRegex(@",(?=\d{3}\b)")]
    private static partial Regex Thousands { get; }

    /// <summary>Capital letters matter: "us" is usually a pronoun.</summary>
    [GeneratedRegex(@"\b(?:US|USA|United States|EU|Europe|European)\b")]
    private static partial Regex Region { get; }

    [GeneratedRegex(@"\b(?:home|house|travel|trip|auto|car|vehicle)\b", RegexOptions.IgnoreCase)]
    private static partial Regex Product { get; }
}
