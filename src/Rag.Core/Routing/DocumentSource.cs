namespace Rag.Core.Routing;

/// <summary>A place to search, as the planner sees it.</summary>
/// <param name="Name">The category in the chunk metadata, for example "us_policy", or one of the two names below.</param>
/// <param name="Products">Empty if its documents aren't about a single product.</param>
public sealed record DocumentSource(string Name, string Description, IReadOnlyList<string> Products)
{
    /// <summary>The records of customers in SQL Server.</summary>
    public const string CustomerDatabase = "customer_database";

    /// <summary>Not a place to search: the assistant answers with its own tools.</summary>
    public const string AssistantTools = "assistant_tools";

    public bool IsDatabase => Name == CustomerDatabase;

    public bool IsTools => Name == AssistantTools;

    public bool IsDocuments => !IsDatabase && !IsTools;
}
