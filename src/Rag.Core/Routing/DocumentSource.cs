namespace Rag.Core.Routing;

/// <summary>A place to search, as the planner sees it.</summary>
/// <param name="Name">The category in the chunk metadata, for example "us_policy".</param>
/// <param name="Products">Empty if its documents aren't about a single product.</param>
public sealed record DocumentSource(string Name, string Description, IReadOnlyList<string> Products);
