using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Catalogue;

/// <summary>The breaking changes a version of an API brings to the partners it is open to (FR-609), in the order of its changes.</summary>
public sealed record PartnerVersionChanges(PartnerRelease Release, ValueList<PartnerChange> Changes)
{
    /// <summary>The notices of these changes of this API: one per operation and per day its guides were published.</summary>
    public IEnumerable<PartnerNotice> Notices(ApiName api) =>
        Changes.Select(change => new PartnerNotice(new NoticedPage(api, change.Change.Operation.Shown()), change.Guide.ReviewedOn)).Distinct();
}

/// <summary>The version in force and the one that breaks it, and where that one stands.</summary>
public sealed record PartnerRelease(ComparedVersions Versions, ReleaseStanding Standing)
{
    /// <summary>The release of this comparison, its version in force served until that day.</summary>
    internal static PartnerRelease Of(VersionComparison comparison, DateOnly? servedUntil) =>
        new(comparison.Versions(), new ReleaseStanding(servedUntil, !comparison.IsMerged()));
}

/// <summary>
/// The date until which the version in force stays served, none while the owner team announced none (FR-305), and whether the one
/// that breaks it is only proposed: its pull request is not merged, and may change or never be.
/// </summary>
public sealed record ReleaseStanding(DateOnly? ServedUntil, bool Proposed);
