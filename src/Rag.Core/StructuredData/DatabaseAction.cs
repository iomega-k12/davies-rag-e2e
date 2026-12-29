using System.Text.Json.Serialization;

namespace Rag.Core.StructuredData;

/// <summary>What to do with a question. The first seven are the fixed functions.</summary>
[JsonConverter(typeof(JsonStringEnumConverter<DatabaseAction>))]
public enum DatabaseAction
{
    FindCustomers,
    PoliciesOfCustomer,
    ShowPolicy,
    PoliciesEndingSoon,
    ClaimsOfCustomer,
    ShowClaim,
    ClaimsWithStatus,

    /// <summary>No function fits, so the model writes SQL.</summary>
    Query,

    /// <summary>The user wants to change something. That is never possible here.</summary>
    Change,

    /// <summary>The database can't answer this.</summary>
    Impossible,
}
