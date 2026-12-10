using Foundry.Application.Catalogue;

namespace Foundry.Api.Catalogue;

/// <summary>
/// The projector of the catalogue (FR-101, FR-102): a hosted service, after the model of
/// <see cref="Proposals.ExpiredProposalsPurge"/>, that runs a pass of <see cref="ProjectCatalogueUseCase"/> at start.
/// Skeleton of DISTILL: one pass at start only; the interval, the projection lock and the logged failure come with DELIVER.
/// </summary>
internal sealed class CatalogueProjection(ProjectCatalogueUseCase project) : BackgroundService
{
    protected override Task ExecuteAsync(CancellationToken stopping)
    {
        project.Handle(new ProjectCatalogueCommand());
        return Task.CompletedTask;
    }
}
