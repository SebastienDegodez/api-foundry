using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Catalogue;

/// <summary>The breaking changes a version of an API brings to the partners it is open to (FR-609), in the order of its changes.</summary>
public sealed record PartnerVersionChanges(PartnerRelease Release, ValueList<PartnerChange> Changes)
{
    /// <summary>The notices of these changes of this API: one per operation and per day its guides were published.</summary>
    public IEnumerable<PartnerNotice> Notices(ApiName api) =>
        Changes.Select(change => new PartnerNotice(new NoticedPage(api, change.Change.Operation.Shown()), change.Guide.ReviewedOn)).Distinct();
}

/// <summary>The version in force and the one that breaks it, and the date until which the former stays served; none while the owner team announced none (FR-305).</summary>
public sealed record PartnerRelease(ComparedVersions Versions, DateOnly? ServedUntil);
