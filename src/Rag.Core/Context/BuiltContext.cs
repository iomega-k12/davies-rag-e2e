using Rag.Core.Search;

namespace Rag.Core.Context;

/// <summary>The chunks that go into the prompt.</summary>
/// <param name="Tokens">What they need now.</param>
/// <param name="TokensBefore">What they and the important ones left out would have needed.</param>
/// <param name="Shortened">How many of them were compressed.</param>
public sealed record BuiltContext(IReadOnlyList<SearchResult> Chunks, int Tokens, int TokensBefore, int Shortened);
