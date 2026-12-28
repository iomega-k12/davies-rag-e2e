namespace Rag.Core.Configuration;

/// <summary>What a folder says about the PDFs inside it. This is the only place that grants access.</summary>
/// <param name="Description">Tells the planner what the folder is about. It has no effect on access.</param>
/// <param name="Products">The products that its documents are about. Empty if they cover all of them.</param>
public sealed record FolderRule(string Collection, string Category, string Region, string[] AllowedRoles, string Description, string[] Products);

/// <summary>The known folders. A PDF in any other folder is rejected.</summary>
public sealed class FolderRules(IReadOnlyDictionary<string, FolderRule> rules)
{
    public static FolderRules Load(string path) => new(JsonFile.Read<Dictionary<string, FolderRule>>(path));

    public IEnumerable<FolderRule> All => rules.Values;

    public IEnumerable<string> Collections => All.Select(rule => rule.Collection).Distinct();

    public FolderRule Get(string folder) =>
        rules.GetValueOrDefault(folder)
        ?? throw new RagException($"The folder '{folder}' isn't listed in folders.json, so nobody has been given access to it.");
}
