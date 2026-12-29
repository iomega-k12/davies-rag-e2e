namespace Rag.Core.StructuredData;

/// <summary>A row of dbo.Policies: the contract of one customer, not the policy document.</summary>
internal sealed class Policy
{
    public required string PolicyNumber { get; init; }
    public required string CustomerNumber { get; init; }
    public required Customer Customer { get; init; }
    public required string PolicyType { get; init; }

    /// <summary>Active, Expired or Cancelled. SQL Server calculates it from the dates.</summary>
    public required string Status { get; init; }

    public required DateOnly StartDate { get; init; }
    public required DateOnly EndDate { get; init; }
    public DateOnly? CancelledOn { get; init; }
    public required decimal AnnualPremium { get; init; }
    public required decimal CoverLimit { get; init; }
}
