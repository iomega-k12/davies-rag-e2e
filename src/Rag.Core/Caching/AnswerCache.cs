using Rag.Core.Access;
using Rag.Core.Answering;
using Rag.Core.Embeddings;
using Rag.Core.Guardrails;
using Rag.Core.Prompts;
using Rag.Core.Search;
using Rag.Core.Storage;

namespace Rag.Core.Caching;

/// <summary>Finds a stored answer that also fits a new question, and stores new ones.</summary>
/// <remarks>It is only for speed. Whatever fails here, the question is answered without it.</remarks>
/// <param name="models">The names of the models that answers depend on.</param>
public sealed class AnswerCache(
    ISemanticCache cache, IEmbedder embedder, SameQuestionChecker checker, IDocumentVersion documents, string models)
{
    /// <summary>Less similar questions never mean the same. Above it, the similarity decides nothing.</summary>
    public const double MinimumSimilarity = 0.6;

    /// <summary>Some of these differ in a figure and are left out before the model reads the rest.</summary>
    private const int Closest = 10;

    private const int Candidates = 3;

    /// <summary>Looks for exactly the same text. This needs no model, so it takes only milliseconds.</summary>
    /// <param name="question">Complete without the chat before it.</param>
    public Task<CacheLookup> FindSameAsync(UserAccess user, SearchRequest request, string question, CancellationToken cancel = default) =>
        TryAsync(async () =>
        {
            var version = await documents.GetAsync(user, cancel);
            var slot = new CacheSlot(CacheKey.Create(user, request, PromptTemplate.Versions, models, version), Normalize(question));
            return await cache.FindSameAsync(slot, cancel) is { } found
                ? Hit(slot, found, "same question")
                : new CacheLookup(slot, null, "no such question");
        }, cancel);

    /// <summary>Looks for the same question in other words: by meaning, then exact terms in code, then the model.</summary>
    public Task<CacheLookup> FindSimilarAsync(CacheSlot slot, CancellationToken cancel = default) =>
        TryAsync(async () =>
        {
            slot = slot with { Vector = (await embedder.EmbedAsync([slot.Question], cancel))[0] };
            var candidates = (await cache.FindSimilarAsync(slot, Closest, cancel))
                .Where(stored => stored.Similarity >= MinimumSimilarity && ExactTerms.Agree(stored.Question, slot.Question))
                .Take(Candidates).ToList();

            return candidates.Count > 0
                && await checker.FindAsync(slot.Question, [.. candidates.Select(stored => stored.Question)], cancel) is { } index
                    ? Hit(slot, candidates[index], "same meaning")
                    : new CacheLookup(slot, null, "nothing that fits");
        }, cancel);

    /// <summary>Stores a checked answer. Declined and stopped ones are ignored: the document that answers them may come tomorrow.</summary>
    public async Task StoreAsync(CacheSlot slot, Answer answer, CancellationToken cancel = default)
    {
        // The question is stored too, so it must not contain someone's card or account number.
        if (!answer.Answered || slot.Vector is null || OutputRules.Check(slot.Question, "") is not null)
            return;

        try
        {
            await cache.StoreAsync(slot, answer, cancel);
        }
        catch (Exception) when (!cancel.IsCancellationRequested)
        {
            // The answer is ready. Not storing it only costs time later.
        }
    }

    private static async Task<CacheLookup> TryAsync(Func<Task<CacheLookup>> find, CancellationToken cancel)
    {
        try
        {
            return await find();
        }
        catch (Exception) when (!cancel.IsCancellationRequested)
        {
            return CacheLookup.Unavailable;
        }
    }

    private static CacheLookup Hit(CacheSlot slot, CachedAnswer found, string why)
    {
        var minutes = (int)(DateTimeOffset.UtcNow - found.StoredAt).TotalMinutes;
        var age = minutes < 1 ? "just now" : minutes < 60 ? $"{minutes} min ago" : $"{minutes / 60} h ago";
        return new CacheLookup(slot, found.Answer with { FromCache = true }, $"{why}, answered {age}");
    }

    /// <summary>Only spaces are ignored. Anything else could matter: "US" isn't "us".</summary>
    private static string Normalize(string question) => string.Join(' ', question.Split(default(char[]), StringSplitOptions.RemoveEmptyEntries));
}
