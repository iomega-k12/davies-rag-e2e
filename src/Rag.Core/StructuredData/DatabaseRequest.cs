using System.ComponentModel;

namespace Rag.Core.StructuredData;

/// <summary>What the model returns, as JSON. Code checks it before anything runs.</summary>
public sealed record DatabaseRequest(
    [property: Description("The function that answers the whole question, or Query, Change or Impossible")] DatabaseAction Action,
    [property: Description("The value for the function, otherwise an empty text")] string Value,
    [property: Description("Only for Query: one SELECT statement, otherwise an empty text")] string Sql)
{
    /// <summary>Shown with the answer, so that the user can check what was asked.</summary>
    public string Describe() => Action switch
    {
        DatabaseAction.FindCustomers => $"customers matching '{Value}'",
        DatabaseAction.PoliciesOfCustomer => $"policies of customer '{Value}'",
        DatabaseAction.ShowPolicy => $"policy {Value}",
        DatabaseAction.PoliciesEndingSoon => $"active policies that end within {Value} days",
        DatabaseAction.ClaimsOfCustomer => $"claims of customer '{Value}'",
        DatabaseAction.ShowClaim => $"claim {Value}",
        DatabaseAction.ClaimsWithStatus => $"claims with the status '{Value}'",
        DatabaseAction.Query => "generated SQL",
        _ => "",
    };
}
