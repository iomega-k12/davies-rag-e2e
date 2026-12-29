using Rag.Core.StructuredData;

namespace Rag.Core.Search;

/// <param name="SourceFile">For example "us-policies/us-home.pdf".</param>
/// <param name="Region">US, EU or Global. The titles don't always show it.</param>
/// <param name="ChunkStrategy">How the chunk was made. The rows of a "table" chunk are on separate lines.</param>
public sealed record SearchResult(float Score, string Title, int Page, string Section, string Text, string ChunkStrategy, string SourceFile, string Region)
{
    /// <summary>The <see cref="ChunkStrategy"/> of rows from the customer database. They have no page and no file.</summary>
    public const string DatabaseStrategy = "database";

    /// <summary>The <see cref="ChunkStrategy"/> of a preview from an online search.</summary>
    public const string WebStrategy = "web";

    /// <summary>The <see cref="ChunkStrategy"/> of what a tool returned, such as the weather.</summary>
    public const string ToolStrategy = "tool";

    public bool IsFromDatabase => ChunkStrategy == DatabaseStrategy;

    public bool IsFromWeb => ChunkStrategy == WebStrategy;

    public bool IsFromTool => ChunkStrategy == ToolStrategy;

    /// <summary>The address of a website. Null for everything else.</summary>
    public string? Url { get; init; }

    /// <summary>The SQL that a model wrote for these rows, so that the user can check it. Null for everything else.</summary>
    public string? Sql { get; init; }

    /// <summary>The rows from the customer database, to show them as a table. Null for everything else.</summary>
    public QueryTable? Table { get; init; }
}
