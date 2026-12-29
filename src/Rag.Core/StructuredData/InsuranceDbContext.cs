using Microsoft.EntityFrameworkCore;

namespace Rag.Core.StructuredData;

/// <summary>The three tables, for the fixed functions. The scripts in scripts\database create them, not EF Core.</summary>
internal sealed class InsuranceDbContext(DbContextOptions<InsuranceDbContext> options) : DbContext(options)
{
    public DbSet<Customer> Customers => Set<Customer>();
    public DbSet<Policy> Policies => Set<Policy>();
    public DbSet<Claim> Claims => Set<Claim>();

    protected override void OnModelCreating(ModelBuilder model)
    {
        model.Entity<Customer>().HasKey(customer => customer.CustomerNumber);
        model.Entity<Policy>().HasKey(policy => policy.PolicyNumber);
        model.Entity<Policy>().HasOne(policy => policy.Customer).WithMany().HasForeignKey(policy => policy.CustomerNumber);
        model.Entity<Claim>().HasKey(claim => claim.ClaimNumber);
        model.Entity<Claim>().HasOne(claim => claim.Policy).WithMany().HasForeignKey(claim => claim.PolicyNumber);
    }
}
