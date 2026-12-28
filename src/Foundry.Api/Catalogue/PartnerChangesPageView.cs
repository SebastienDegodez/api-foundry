using Foundry.Api.Shared;
using Foundry.Application.Catalogue;

namespace Foundry.Api.Catalogue;

/// <summary>A page of the versions of an API that break something for a partner, as JSON (FR-609).</summary>
internal sealed record PartnerChangesPageView(string Api, IReadOnlyList<PartnerVersionChangesViewModel> Versions, PageView Page)
{
    public static PartnerChangesPageView Of(PartnerChangesViewModel changes, Paging paging)
    {
        var (rows, page) = paging.Cut(changes.Versions);
        return new(changes.Api, rows, page);
    }
}
