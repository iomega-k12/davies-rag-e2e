namespace Rag.Core.Access;

/// <summary>Who is asking.</summary>
/// <param name="Region">US, EU or All. It has to be stated: a forgotten region must never mean "everywhere".</param>
/// <remarks>In production these values come from the sign-in, never from something the user can type.</remarks>
public sealed record UserAccess(string Name, string Role, string Region)
{
    public const string AllRegions = "All";
}
