using Rag.Core.Configuration;
using Rag.Core.Pipeline;

namespace Rag.Core.Storage;

/// <summary>Everything that makes one version of a document different from another.</summary>
/// <remarks>The title, product and access rule are included, so changing only one of those is noticed too.</remarks>
public sealed record Fingerprint(
    string FileHash, string Title, string ProductType, string ProductCode, string Category, string Region, string AllowedRoles)
{
    public static Fingerprint Create(string fileHash, DocumentInfo info, FolderRule rule) => new(
        fileHash, info.Title, info.ProductType ?? "", info.ProductCode ?? "", rule.Category, rule.Region, Join(rule.AllowedRoles));

    /// <summary>One text instead of a list, because C# compares lists by reference.</summary>
    internal static string Join(IEnumerable<string> roles) => string.Join(",", roles.Order(StringComparer.Ordinal));
}

/// <param name="IsActive">True if search can find any chunk of this version.</param>
public sealed record StoredVersion(string Collection, string SourceFile, int Version, Fingerprint Fingerprint, bool IsActive);
