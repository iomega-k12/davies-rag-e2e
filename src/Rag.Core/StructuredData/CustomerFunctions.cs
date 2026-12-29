using Microsoft.EntityFrameworkCore;

namespace Rag.Core.StructuredData;

/// <summary>Function 1: customers.</summary>
internal static class CustomerFunctions
{
    /// <param name="text">A customer number, a name or a part of it, or a city.</param>
    public static Task<QueryTable> FindAsync(InsuranceDbContext database, string text, CancellationToken cancel) =>
        QueryTable.ReadAsync(
            from customer in database.Customers.Matching(text, orCity: true)
            orderby customer.CustomerNumber
            select new { customer.CustomerNumber, customer.FullName, customer.City, customer.Email, customer.Phone }, cancel);

    /// <summary>EF Core sends the text as a parameter, so it can never become part of the SQL.</summary>
    public static IQueryable<Customer> Matching(this DbSet<Customer> customers, string text, bool orCity = false) =>
        customers.Where(customer => customer.CustomerNumber == text || customer.FullName.Contains(text) || (orCity && customer.City == text));
}
