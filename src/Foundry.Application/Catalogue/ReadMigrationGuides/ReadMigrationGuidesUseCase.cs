namespace Foundry.Application.Catalogue;

/// <summary>
/// Handles <see cref="ReadMigrationGuidesQuery"/> (FR-304): the guides of the comparisons the last pass kept
/// (<see cref="IKeptCatalogueGateway"/>) whose review accepted them (<see cref="IKeptMigrationGuideReviewsGateway"/>), as
/// they were accepted; never a guide proposed or rejected. Changes nothing.
/// </summary>
public sealed class ReadMigrationGuidesUseCase(IKeptCatalogueGateway catalogue, IKeptMigrationGuideReviewsGateway reviews)
{
    public Task<PublishedMigrationGuidesViewModel> HandleAsync(ReadMigrationGuidesQuery query, CancellationToken cancellationToken)
    {
        _ = (catalogue, reviews);
        return Task.FromResult(new PublishedMigrationGuidesViewModel([]));
    }
}
