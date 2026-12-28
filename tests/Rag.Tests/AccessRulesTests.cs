using Rag.Core.Access;
using Rag.Core.Configuration;

namespace Rag.Tests;

/// <summary>Uses the app's own folders.json and users.json, so a mistake in either file fails here.</summary>
public class AccessRulesTests
{
    private static readonly FolderRules Rules = FolderRules.Load(Path.Combine(AppContext.BaseDirectory, "folders.json"));

    private static readonly Dictionary<string, UserAccess> Users =
        JsonFile.Read<Dictionary<string, UserAccess>>(Path.Combine(AppContext.BaseDirectory, "users.json"));

    [Theory]
    [InlineData("us", "us_policies")]
    [InlineData("eu", "eu_policies")]
    [InlineData("exec", "us_policies", "eu_policies", "financial")]
    public void Each_user_searches_only_their_own_collections(string user, params string[] expected) =>
        Assert.Equal(expected, AccessRules.AllowedFolders(Users[user], Rules).Select(rule => rule.Collection));

    [Theory]
    [InlineData("visitor", "All")]
    [InlineData("business_user", "")]
    [InlineData("business_user", "Global")] // the region of the financial reports, but not the role
    public void Anything_unexpected_sees_nothing(string role, string region) =>
        Assert.Empty(AccessRules.AllowedFolders(new UserAccess("Visitor", role, region), Rules));

    [Theory]
    [InlineData("us", "business_user", "US")]
    [InlineData("eu", "business_user", "EU")]
    [InlineData("exec", "executive", null)]
    public void Every_chunk_is_checked_too(string user, string role, string? region)
    {
        var conditions = AccessRules.RequiredFilter(Users[user]).Must.Select(condition => condition.Field).ToList();

        Assert.True(conditions.Single(field => field.Key == "is_active").Match.Boolean);
        Assert.Equal(role, conditions.Single(field => field.Key == "allowed_roles").Match.Keyword);
        Assert.Equal(region, conditions.SingleOrDefault(field => field.Key == "region")?.Match.Keyword);
    }
}
