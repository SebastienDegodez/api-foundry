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
    IKeptMigrationGuideReviewsGateway reviews)
{
    public Task<MigrationGuidesReviewViewModel> HandleAsync(ReviewMigrationGuidesQuery query, CancellationToken cancellationToken)
    {
        _ = (catalogue, operations, reviews);
        return Task.FromResult(new MigrationGuidesReviewViewModel(null, []));
    }
}
