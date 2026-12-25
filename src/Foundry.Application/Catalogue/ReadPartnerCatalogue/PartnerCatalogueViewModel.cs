using Foundry.Domain.Catalogue;

namespace Foundry.Application.Catalogue;

/// <summary>Read model of the « Portail partenaires » (FR-601): the caller's company, its slug and its name, and the APIs open to it, by name, and the notices of their breaking changes.</summary>
public sealed record PartnerCatalogueViewModel(string Company, string Name, IReadOnlyList<PartnerApiViewModel> Apis)
{
    /// <summary>Whether the caller is the administrator declared for the company: « rôle : administrateur » (FR-603).</summary>
    public bool Administrator { get; init; }

    /// <summary>The breaking changes of these APIs whose migration guide is published, the most recent first (FR-609).</summary>
    public IReadOnlyList<PartnerNoticeViewModel> Notices { get; init; } = [];
}

/// <summary>
/// A notice (FR-609): « Changement cassant sur acme-payments · refunds.create · 2026-12-15 », the API whose « Changements »
/// page it leads to, the operation, and the day the owner team published the guide (UTC).
/// </summary>
public sealed record PartnerNoticeViewModel(string Api, string Operation, DateOnly PublishedOn)
{
    public static PartnerNoticeViewModel Of(PartnerNotice notice) => new(notice.Page.Api.Value, notice.Page.Operation, notice.PublishedOn);
}
