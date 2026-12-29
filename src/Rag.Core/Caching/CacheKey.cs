using System.Security.Cryptography;
using System.Text.Json;
using Rag.Core.Access;
using Rag.Core.Answering;
using Rag.Core.Search;

namespace Rag.Core.Caching;

/// <summary>Everything besides the question that can change the answer. Only entries with the same key are compared at all.</summary>
/// <param name="Role">Together with the region, this is the access group.</param>
/// <param name="Product">The filter that the user set, not one that the planner chose.</param>
/// <param name="Prompts">The versions of all prompts.</param>
/// <param name="Models">The models that wrote, checked and embedded.</param>
/// <param name="Documents">Changes with every document that this user may see.</param>
/// <param name="Style">A brief answer must not be shown to someone who wants details.</param>
public sealed record CacheKey(
    string Role, string Region, string? Product, string? Category, string Prompts, string Models, string Documents, AnswerStyle Style = AnswerStyle.Standard)
{
    public static CacheKey Create(UserAccess user, SearchRequest request, string prompts, string models, string documents) =>
        new(user.Role, user.Region, request.Product, request.Category, prompts, models, documents, request.Style);

    /// <summary>For counting only. The scope is what keeps the groups apart.</summary>
    public string Group => $"{Role} {Region}";

    /// <summary>All parts as one short code. JSON keeps them apart, so "a" + "bc" isn't the same as "ab" + "c".</summary>
    public string Scope => Convert.ToHexStringLower(SHA256.HashData(JsonSerializer.SerializeToUtf8Bytes(this, Options)));

    private static readonly JsonSerializerOptions Options = new() { IgnoreReadOnlyProperties = true };
}
