using Foundry.Application.Shared;

namespace Foundry.Application.Catalogue;

/// <summary>
/// Handles <see cref="ReadMigrationGuidesQuery"/> (FR-304): the guides of the comparisons the last pass kept
/// (<see cref="IKeptCatalogueGateway"/>) whose review accepted them (<see cref="IKeptMigrationGuideReviewsGateway"/>), as
/// they were accepted; never a guide proposed or rejected. Changes nothing.
/// </summary>
public sealed class ReadMigrationGuidesUseCase(IKeptCatalogueGateway catalogue, IKeptMigrationGuideReviewsGateway reviews, IUserAuthorization authorization)
{
    public async Task<PublishedMigrationGuidesViewModel> HandleAsync(ReadMigrationGuidesQuery query, CancellationToken cancellationToken)
    {
        var guides = await MigrationGuideSources.NamedAsync(catalogue, query.Api, authorization.TeamSpaces(), cancellationToken);
        var reviewed = await reviews.ReadAsync(query.Api, cancellationToken);
        return new PublishedMigrationGuidesViewModel([.. guides
            .Select(guide => (Guide: guide, Review: reviewed.Of(guide.Id)))
            .Where(guide => guide.Review?.IsAccepted() == true)
            .Select(guide => MigrationGuideViewModel.Of(guide.Guide, guide.Review))]);
    }
}
