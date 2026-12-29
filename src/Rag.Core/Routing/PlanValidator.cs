using Rag.Core.Context;

namespace Rag.Core.Routing;

/// <summary>Turns the model's draft into a plan that is safe to run. Whatever isn't allowed or doesn't exist is left out.</summary>
internal static class PlanValidator
{
    private const int MoreSearches = 2;

    /// <param name="history">The messages before the question. Empty for a first question.</param>
    public static QueryPlan Check(
        QueryPlanDraft draft, string question, IReadOnlyList<string> history, IReadOnlyList<DocumentSource> allowed, string? userProduct)
    {
        var known = ExactValues.Find(string.Join('\n', history.Append(question)));

        // A first question is already complete, so nobody rewrites it.
        var rewritten = draft.Question?.Trim() ?? "";
        var isUsable = history.Count > 0 && rewritten.Length > 0
            && ExactValues.Find(question).IsSubsetOf(ExactValues.Find(rewritten)) && ExactValues.Find(rewritten).All(IsKnown);
        var complete = isUsable ? rewritten : question;

        // The model can say that the chat is needed, and still copy the question.
        var isComplete = history.Count == 0 || (isUsable && !(draft.NeedsChat && rewritten.Equals(question, StringComparison.OrdinalIgnoreCase)));

        var searches = (draft.Searches ?? [])
            .Select(search => search?.Trim() ?? "")
            .Where(search => search.Length > 0 && ExactValues.Find(search).All(IsKnown))
            .Where(search => !search.Equals(complete, StringComparison.OrdinalIgnoreCase))
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .Take(MoreSearches);

        IReadOnlyList<DocumentSource> documents = [.. allowed.Where(source => source.IsDocuments)];

        // Searching too much is only slow. Searching nothing would give a wrong "I don't know".
        var chosen = allowed.Where(source => draft.Sources?.Contains(source.Name) == true).ToList();
        if (chosen.Count == 0)
            chosen = [.. documents];   // customer records are only read on purpose
        var chosenDocuments = chosen.Where(source => source.IsDocuments).ToList();

        // The financial reports have no product, so this filter would hide all of them.
        var product = userProduct is null && chosenDocuments.Count > 0 && chosenDocuments.All(source => source.Products.Contains(draft.Product)) ? draft.Product : null;

        return new QueryPlan(
            complete, [.. searches], [.. chosen.Select(source => source.Name)], product,
            IsNarrowed: product is not null || chosenDocuments.Count < documents.Count) { IsComplete = isComplete };

        // "And the year before?" after a question about 2025 rightly becomes 2024.
        bool IsKnown(string value) => known.Contains(value)
            || (value.Length == 4 && int.TryParse(value, out var year) && (known.Contains($"{year - 1}") || known.Contains($"{year + 1}")));
    }
}
