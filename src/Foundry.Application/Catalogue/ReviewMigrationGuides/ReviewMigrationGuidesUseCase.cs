using Foundry.Application.Shared;
namespace Foundry.Application.Catalogue;

/// <summary>
/// Handles <see cref="ReviewMigrationGuidesQuery"/> (FR-304, FR-410, NFR-02): the guides proposed for the breaking changes
/// of the comparisons the last pass kept (<see cref="IKeptCatalogueGateway"/>), their calls drawn from the requests of the
/// verified examples kept beside the operations (<see cref="IKeptApiOperationsGateway"/>), and the reviews recorded
/// (<see cref="IKeptMigrationGuideReviewsGateway"/>); none for a caller of no owner team. Changes nothing, reads neither
/// Microcks nor the forge nor the traffic.
/// </summary>
public sealed class ReviewMigrationGuidesUseCase(
    IKeptCatalogueGateway catalogue,
    IKeptApiOperationsGateway operations,
    IKeptMigrationGuideReviewsGateway reviews,
    IUserAuthorization authorization)
{
    public async Task<MigrationGuidesReviewViewModel> HandleAsync(ReviewMigrationGuidesQuery query, CancellationToken cancellationToken)
    {
        var proposed = await MigrationGuideSources.ProposedAsync(catalogue, operations, query.Api, authorization.TeamSpaces(), cancellationToken);
        if (proposed.Team is null)
        {
            return new MigrationGuidesReviewViewModel(null, []);
        }

        var reviewed = await reviews.ReadAsync(query.Api, cancellationToken);
        return new MigrationGuidesReviewViewModel(proposed.Team.Value, [.. proposed.Guides.Select(guide => MigrationGuideViewModel.Of(guide, reviewed.Of(guide.Id)))]);
    }
}
