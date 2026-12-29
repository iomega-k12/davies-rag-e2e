using System.Text.RegularExpressions;
using Microsoft.Extensions.AI;
using Rag.Core.Answering;
using Rag.Core.Context;
using Rag.Core.Models;
using Rag.Core.Prompts;

namespace Rag.Core.Guardrails;

/// <summary>Finds claims that the cited sources don't support. This is the check for hallucinations.</summary>
/// <param name="model">The large model. This is the harder job, and a miss is expensive.</param>
public sealed partial class GroundingChecker(IChatClient model)
{
    private readonly PromptTemplate _template = PromptTemplate.Load("grounding");

    /// <param name="sources">All that the answer could use. Only the ones it cites count as support.</param>
    /// <exception cref="RagException">The check couldn't run. An unchecked answer looks the same as a checked one, so it isn't shown.</exception>
    public async Task<GroundingResult> CheckAsync(string question, string answer, IReadOnlyList<Source> sources, CancellationToken cancel = default)
    {
        // Figures first, in code: free, exact, and a wrong one is the most expensive mistake.
        var numbers = Citations.Find(answer);
        IReadOnlyList<Source> cited = [.. sources.Where(source => numbers.Contains(source.Number))];
        var unknown = FindUnknownFigures(question, answer, cited);
        if (unknown.Count > 0)
            return new GroundingResult(0, "figure not in the cited sources", [$"These figures aren't in the sources you cited: {string.Join(", ", unknown)}."]);

        var prompt = _template.Fill(new Dictionary<string, string>
        {
            ["sources"] = SourceFormatter.Format(sources),
            ["cited"] = string.Concat(cited.Select(source => $"[{source.Number}]")),
            ["question"] = question,
            ["answer"] = answer,
        });
        try
        {
            var response = await model.GetResponseAsync<ClaimList>(prompt, JsonReply.Options, cancellationToken: cancel);
            if (response.TryGetResult(out var list) && list?.Claims is { } claims)
                return Judge(claims, question, sources, cited);
        }
        catch (Exception ex) when (!cancel.IsCancellationRequested)
        {
            throw new RagException("The answer couldn't be checked, so it isn't shown. Please try again.", ex);
        }
        throw new RagException("The answer couldn't be checked, so it isn't shown. Please try again.");
    }

    private static GroundingResult Judge(Claim[] claims, string question, IReadOnlyList<Source> sources, IReadOnlyList<Source> cited)
    {
        // "Nothing was wrong" must not be the result if nothing was checked.
        if (claims.Length == 0)
            return new GroundingResult(0, "nothing to check", ["The answer states nothing that a source could support. Answer the question itself."]);

        var problems = claims.Where(claim => !IsSupported(claim, question, cited))
            .Select(claim => IsSupported(claim, question, sources) ? DescribeMissing(claim) : Describe(claim)).ToList();
        return new GroundingResult(claims.Length, $"{problems.Count} of {claims.Length} claims not supported", problems);
    }

    /// <remarks>
    /// The model copies the right words nearly always, but sometimes still calls a wrong claim supported. For "HO-93 costs $35",
    /// it copied "HO-93: 2% of its value". So code compares the figures: if each side has one that the other hasn't, they differ.
    /// A figure that is only missing isn't a problem. It can be in the sentence before the copied one.
    /// </remarks>
    private static bool IsSupported(Claim claim, string question, IReadOnlyList<Source> sources)
    {
        if (!claim.IsSupported || sources.FirstOrDefault(source => source.Number == claim.Source) is not { } source)
            return false;

        // The year of an edition is in the title, not in the sentence.
        var known = Figures($"{claim.Evidence}\n{source.Chunk.Title}\n{question}");
        var stated = Figures(Citations.Remove(claim.Text));
        return stated.IsSubsetOf(known) || Figures(claim.Evidence).IsSubsetOf(stated);
    }

    /// <summary>The claim is right, but nobody could look it up.</summary>
    private static string DescribeMissing(Claim claim) => $"Source [{claim.Source}] supports this, but you didn't cite it: \"{claim.Text}\".";

    private static string Describe(Claim claim) =>
        $"No source supports this: \"{claim.Text}\"."
        + (string.IsNullOrWhiteSpace(claim.Evidence) ? "" : $" The source says: \"{claim.Evidence}\".");

    /// <summary>Every amount, number and code must be in a cited source, or in the question ("if I am 75").</summary>
    internal static IReadOnlyList<string> FindUnknownFigures(string question, string answer, IReadOnlyList<Source> sources)
    {
        var known = Figures(string.Join('\n', sources.Select(source => $"{source.Chunk.Title}\n{source.Chunk.Section}\n{source.Chunk.Text}")));
        known.UnionWith(Figures(question));
        return [.. Figures(ListNumber.Replace(Citations.Remove(answer), "")).Where(figure => !known.Contains(figure))];
    }

    /// <summary>Models like special hyphens and leave out separators. "HO‑100" is HO-100, and "$1500" is "$1,500".</summary>
    private static HashSet<string> Figures(string text) => ExactValues.Find(Separator.Replace(Hyphen.Replace(text, "-"), ""));

    [GeneratedRegex(@"[\u2010\u2011\u2012\u2013\u2212]")]
    private static partial Regex Hyphen { get; }

    [GeneratedRegex(@"(?<=\d),(?=\d{3}(?!\d))")]
    private static partial Regex Separator { get; }

    /// <summary>"1." at the start of a line only counts the items of a list.</summary>
    [GeneratedRegex(@"^\s*\d{1,2}[.)]\s", RegexOptions.Multiline)]
    private static partial Regex ListNumber { get; }
}
