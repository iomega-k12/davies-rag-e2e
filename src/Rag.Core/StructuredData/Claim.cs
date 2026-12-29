namespace Rag.Core.StructuredData;

/// <summary>A row of dbo.Claims.</summary>
internal sealed class Claim
{
    public required string ClaimNumber { get; init; }
    public required string PolicyNumber { get; init; }
    public required Policy Policy { get; init; }
    public required DateOnly ClaimDate { get; init; }
    public required string Description { get; init; }
    public required string Status { get; init; }
    public required decimal ClaimedAmount { get; init; }

    /// <summary>Only set for a paid claim.</summary>
    public decimal? PaidAmount { get; init; }
}
