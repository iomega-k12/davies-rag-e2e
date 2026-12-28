using Rag.Core;
using Rag.Core.Access;
using Rag.Core.Configuration;

namespace Rag.Cli;

/// <summary>The users in users.json. In production, the sign-in decides who is asking.</summary>
internal static class SimulatedUsers
{
    public static Dictionary<string, UserAccess> Load() =>
        JsonFile.Read<Dictionary<string, UserAccess>>(Path.Combine(AppContext.BaseDirectory, "users.json"));

    public static UserAccess Get(string name)
    {
        var users = Load();
        return users.GetValueOrDefault(name)
            ?? throw new RagException($"Unknown user. Choose one of: {string.Join(", ", users.Keys)}.");
    }
}
