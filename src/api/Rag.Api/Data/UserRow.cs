namespace Rag.Api.Data;

/// <summary>A row of dbo.Users. The role and the region decide what the user may see.</summary>
internal sealed class UserRow
{
    public required string UserId { get; init; }
    public required string DisplayName { get; init; }
    public required string Role { get; init; }
    public required string Region { get; init; }
}
