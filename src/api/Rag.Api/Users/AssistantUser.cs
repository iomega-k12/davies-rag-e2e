using Rag.Core.Access;

namespace Rag.Api.Users;

/// <summary>A known user. What they may see comes from the database, never from the request.</summary>
internal sealed record AssistantUser(string UserId, UserAccess Access);
