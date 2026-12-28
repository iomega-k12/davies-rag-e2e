using Rag.Core.Access;
using Rag.Core.Configuration;

namespace Rag.Cli;

/// <summary>The users in users.json. In production, the sign-in decides who is asking.</summary>
internal static class SimulatedUsers
{
    public static Dictionary<string, UserAccess> Load() =>
        JsonFile.Read<Dictionary<string, UserAccess>>(Path.Combine(AppContext.BaseDirectory, "users.json"));
}
