using Rag.Core.Pipeline;
using Rag.Core.Storage;

namespace Rag.Tests;

public class VersionPlanTests
{
    private static readonly Fingerprint Old = new("hash-1", "Home", "home", "HO-100", "us_policy", "US", "business_user,executive");
    private static readonly Fingerprint New = Old with { FileHash = "hash-2" };

    [Fact]
    public void A_new_pdf_becomes_version_1() =>
        Assert.Equal(new VersionPlan(IngestStatus.Added, 1, true, false), VersionPlan.Create([], New));

    [Fact]
    public void An_unchanged_pdf_costs_nothing() =>
        Assert.Equal(new VersionPlan(IngestStatus.Unchanged, 1, false, false), VersionPlan.Create([Stored(1, Old)], Old));

    [Fact]
    public void A_changed_pdf_gets_the_next_version() =>
        Assert.Equal(new VersionPlan(IngestStatus.Updated, 2, true, true), VersionPlan.Create([Stored(1, Old)], New));

    [Fact]
    public void Changing_only_the_title_or_the_access_rule_counts_as_a_change()
    {
        Assert.Equal(IngestStatus.Updated, VersionPlan.Create([Stored(1, Old)], Old with { Title = "House" }).Status);
        Assert.Equal(IngestStatus.Updated, VersionPlan.Create([Stored(1, Old)], Old with { AllowedRoles = "executive" }).Status);
    }

    [Fact]
    public void A_deleted_pdf_that_comes_back_is_shown_again_without_processing() =>
        Assert.Equal(new VersionPlan(IngestStatus.Restored, 1, false, true), VersionPlan.Create([Stored(1, Old, false)], Old));

    [Fact]
    public void Going_back_to_an_old_pdf_shows_its_old_version() =>
        Assert.Equal(new VersionPlan(IngestStatus.Restored, 1, false, true), VersionPlan.Create([Stored(1, Old, false), Stored(2, New)], Old));

    [Fact]
    public void Hidden_versions_still_count_when_choosing_the_next_number() =>
        Assert.Equal(3, VersionPlan.Create([Stored(1, Old), Stored(2, New, false)], Old with { FileHash = "hash-3" }).Version);

    [Fact]
    public void An_interrupted_run_is_repaired() =>
        Assert.Equal(new VersionPlan(IngestStatus.Unchanged, 2, false, true), VersionPlan.Create([Stored(1, Old), Stored(2, New)], New));

    [Fact]
    public void Force_processes_an_unchanged_pdf() =>
        Assert.Equal(new VersionPlan(IngestStatus.Updated, 2, true, true), VersionPlan.Create([Stored(1, Old)], Old, force: true));

    [Fact]
    public void The_order_of_roles_does_not_matter() =>
        Assert.Equal(Fingerprint.Join(["executive", "business_user"]), Fingerprint.Join(["business_user", "executive"]));

    private static StoredVersion Stored(int version, Fingerprint fingerprint, bool isActive = true) =>
        new("us_policies", "us-policies/us-home.pdf", version, fingerprint, isActive);
}
