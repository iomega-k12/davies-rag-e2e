using Rag.Core.Storage;

namespace Rag.Core.Pipeline;

/// <summary>What has to happen to one PDF that is still in its folder.</summary>
/// <param name="Version">The version that search should find afterwards.</param>
/// <param name="NeedsProcessing">True if the PDF must be read and embedded. Only this costs money.</param>
/// <param name="ChangesVisibility">True if a stored version has to be shown or hidden.</param>
public sealed record VersionPlan(IngestStatus Status, int Version, bool NeedsProcessing, bool ChangesVisibility)
{
    /// <param name="stored">All stored versions of this PDF, visible or hidden.</param>
    /// <param name="force">Process the PDF again, even if nothing changed.</param>
    public static VersionPlan Create(IReadOnlyList<StoredVersion> stored, Fingerprint current, bool force = false)
    {
        if (stored.Count == 0)
            return new(IngestStatus.Added, 1, NeedsProcessing: true, ChangesVisibility: false);

        var match = force ? null : stored.Where(version => version.Fingerprint == current).MaxBy(version => version.Version);
        if (match is null)
            return new(IngestStatus.Updated, stored.Max(version => version.Version) + 1, NeedsProcessing: true, ChangesVisibility: true);

        if (!match.IsActive)
            return new(IngestStatus.Restored, match.Version, NeedsProcessing: false, ChangesVisibility: true);

        // An interrupted run can leave two versions visible. Only the matching one may stay.
        var othersVisible = stored.Any(version => version.IsActive && version.Version != match.Version);
        return new(IngestStatus.Unchanged, match.Version, NeedsProcessing: false, ChangesVisibility: othersVisible);
    }
}
