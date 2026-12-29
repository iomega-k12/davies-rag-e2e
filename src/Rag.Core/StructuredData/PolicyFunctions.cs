namespace Rag.Core.StructuredData;

/// <summary>Functions 2 to 4: policies.</summary>
internal static class PolicyFunctions
{
    private const int LongestTime = 3650;

    public static Task<QueryTable> OfCustomerAsync(InsuranceDbContext database, string customer, CancellationToken cancel) =>
        ReadAsync(
            from policy in database.Policies
            join owner in database.Customers.Matching(customer) on policy.CustomerNumber equals owner.CustomerNumber
            orderby policy.PolicyNumber
            select policy, cancel);

    public static Task<QueryTable> ShowAsync(InsuranceDbContext database, string number, CancellationToken cancel) =>
        ReadAsync(database.Policies.Where(policy => policy.PolicyNumber == number), cancel);

    /// <summary>Active policies whose last day is within this many days. The one that ends first comes first.</summary>
    public static Task<QueryTable> EndingSoonAsync(InsuranceDbContext database, string days, CancellationToken cancel)
    {
        if (!int.TryParse(days, out var count) || count is < 0 or > LongestTime)
            throw new DatabaseQueryException($"The value must be a number of days from 0 to {LongestTime}.");

        var last = DateOnly.FromDateTime(DateTime.UtcNow).AddDays(count);
        return ReadAsync(
            from policy in database.Policies
            where policy.Status == "Active" && policy.EndDate <= last
            orderby policy.EndDate
            select policy, cancel);
    }

    private static Task<QueryTable> ReadAsync(IQueryable<Policy> policies, CancellationToken cancel) =>
        QueryTable.ReadAsync(policies.Select(policy => new
        {
            policy.PolicyNumber, policy.CustomerNumber, policy.Customer.FullName, policy.PolicyType, policy.Status,
            policy.StartDate, policy.EndDate, policy.CancelledOn, policy.AnnualPremium, policy.CoverLimit,
        }), cancel);
}
