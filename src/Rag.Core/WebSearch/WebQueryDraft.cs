using System.ComponentModel;

namespace Rag.Core.WebSearch;

/// <summary>What the model returns, as JSON. <see cref="QueryCleaner"/> decides what is sent.</summary>
/// <remarks>The private details come first on purpose: once they are named, the model rarely repeats them in the query.</remarks>
public sealed record WebQueryDraft(
    [property: Description("Every private detail in the question, copied exactly")] string[] PrivateDetails,
    [property: Description("A short query without them, or an empty text")] string Query);
