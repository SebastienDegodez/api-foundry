using Foundry.Api.Shared;
using Foundry.Application.Catalogue;

namespace Foundry.Api.Catalogue;

/// <summary>A page of the migration guides published of an API, as JSON (FR-304).</summary>
internal sealed record PublishedMigrationGuidesPageView(IReadOnlyList<MigrationGuideViewModel> Guides, PageView Page)
{
    public static PublishedMigrationGuidesPageView Of(PublishedMigrationGuidesViewModel published, Paging paging)
    {
        var (rows, page) = paging.Cut(published.Guides);
        return new(rows, page);
    }
}

/// <summary>A page of the review of the migration guides of an API, as JSON (FR-304).</summary>
internal sealed record MigrationGuidesReviewPageView(string? Team, IReadOnlyList<MigrationGuideViewModel> Guides, PageView Page)
{
    public static MigrationGuidesReviewPageView Of(MigrationGuidesReviewViewModel review, Paging paging)
    {
        var (rows, page) = paging.Cut(review.Guides);
        return new(review.Team, rows, page);
    }
}
