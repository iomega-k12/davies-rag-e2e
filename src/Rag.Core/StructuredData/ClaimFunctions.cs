namespace Rag.Core.StructuredData;

/// <summary>Functions 5 to 7: claims.</summary>
internal static class ClaimFunctions
{
    private static readonly string[] Statuses = ["Submitted", "In review", "Approved", "Rejected", "Paid"];

    public static Task<QueryTable> OfCustomerAsync(InsuranceDbContext database, string customer, CancellationToken cancel) =>
        ReadAsync(
            from claim in database.Claims
            join owner in database.Customers.Matching(customer) on claim.Policy.CustomerNumber equals owner.CustomerNumber
            orderby claim.ClaimNumber
            select claim, cancel);

    public static Task<QueryTable> ShowAsync(InsuranceDbContext database, string number, CancellationToken cancel) =>
        ReadAsync(database.Claims.Where(claim => claim.ClaimNumber == number), cancel);

    /// <summary>An unknown status is an error. "No claims" would be a wrong answer.</summary>
    public static Task<QueryTable> WithStatusAsync(InsuranceDbContext database, string status, CancellationToken cancel) =>
        Statuses.Contains(status, StringComparer.OrdinalIgnoreCase)
            ? ReadAsync(database.Claims.Where(claim => claim.Status == status).OrderBy(claim => claim.ClaimNumber), cancel)
            : throw new DatabaseQueryException($"The value must be one of these: {string.Join(", ", Statuses)}.");

    private static Task<QueryTable> ReadAsync(IQueryable<Claim> claims, CancellationToken cancel) =>
        QueryTable.ReadAsync(claims.Select(claim => new
        {
            claim.ClaimNumber, claim.PolicyNumber, claim.Policy.PolicyType, claim.Policy.CustomerNumber, claim.Policy.Customer.FullName,
            claim.ClaimDate, claim.Description, claim.Status, claim.ClaimedAmount, claim.PaidAmount,
        }), cancel);
}
