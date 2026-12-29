namespace Rag.Core.StructuredData;

/// <summary>A row of dbo.Customers.</summary>
/// <remarks>The table also has a date of birth. It is left out here, and the login has no permission to read it.</remarks>
internal sealed class Customer
{
    public required string CustomerNumber { get; init; }
    public required string FullName { get; init; }
    public required string City { get; init; }
    public required string Email { get; init; }
    public required string Phone { get; init; }
}
