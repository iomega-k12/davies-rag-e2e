namespace Rag.Core.StructuredData;

public enum DatabaseOutcome
{
    /// <summary>The query ran. No rows are a result too: "there is no such claim".</summary>
    Found,

    /// <summary>The database holds nothing about this, or no working query was found.</summary>
    NoAnswer,

    /// <summary>The user wanted to change data.</summary>
    ChangeRefused,

    /// <summary>The user may not see the database. Nothing was asked, neither the model nor the database.</summary>
    NoAccess,
}
