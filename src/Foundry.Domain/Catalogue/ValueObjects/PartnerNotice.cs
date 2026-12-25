using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Catalogue;

/// <summary>
/// What tells a partner, on the home page of the « Portail partenaires », that an API open to their company breaks (FR-609):
/// « Changement cassant sur acme-payments · refunds.create · 2026-12-15 », dated by the publication of the guide (UTC).
/// </summary>
public sealed record PartnerNotice(NoticedPage Page, DateOnly PublishedOn)
{
    /// <summary>These notices, each once, the most recent first, then by API and by operation.</summary>
    public static IReadOnlyList<PartnerNotice> MostRecentFirst(IEnumerable<PartnerNotice> notices) =>
        [.. notices.Distinct().OrderByDescending(notice => notice.PublishedOn)
            .ThenBy(notice => notice.Page.Api.Value, StringComparer.Ordinal).ThenBy(notice => notice.Page.Operation, StringComparer.Ordinal)];
}

/// <summary>The API whose « Changements » page a notice leads to, and the operation it names, as the portal shows it.</summary>
public sealed record NoticedPage(ApiName Api, string Operation);
