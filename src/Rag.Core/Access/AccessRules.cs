using Qdrant.Client.Grpc;
using Rag.Core.Configuration;

namespace Rag.Core.Access;

/// <summary>Decides what a user may see. Both methods are always used, so one mistake isn't enough to leak a document.</summary>
public static class AccessRules
{
    /// <summary>The first layer: only the folders this user may see are searched at all.</summary>
    public static IReadOnlyList<FolderRule> AllowedFolders(UserAccess user, FolderRules rules) =>
        [.. rules.All.Where(rule =>
            rule.AllowedRoles.Contains(user.Role)
            && (user.Region == UserAccess.AllRegions || rule.Region == user.Region))];

    /// <summary>The second layer: every chunk is checked too, in case one was stored in the wrong collection.</summary>
    public static Filter RequiredFilter(UserAccess user)
    {
        var filter = new Filter
        {
            Must =
            {
                Conditions.Match("is_active", true),
                Conditions.MatchKeyword("allowed_roles", user.Role),
            },
        };

        if (user.Region != UserAccess.AllRegions)
            filter.Must.Add(Conditions.MatchKeyword("region", user.Region));

        return filter;
    }
}
