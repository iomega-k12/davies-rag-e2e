namespace Rag.Core.Routing;

/// <summary>A place to search, as the planner sees it.</summary>
/// <param name="Name">The category in the chunk metadata, for example "us_policy", or <see cref="CustomerDatabase"/>.</param>
/// <param name="Products">Empty if its documents aren't about a single product.</param>
public sealed record DocumentSource(string Name, string Description, IReadOnlyList<string> Products)
{
    /// <summary>The customer database, the only source that isn't a category of documents.</summary>
    public const string CustomerDatabase = "customer_database";

    public bool IsDatabase => Name == CustomerDatabase;
}
