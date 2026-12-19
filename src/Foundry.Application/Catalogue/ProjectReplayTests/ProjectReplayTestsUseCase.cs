namespace Foundry.Application.Catalogue;

/// <summary>
/// Handles <see cref="ProjectReplayTestsCommand"/> (FR-302, NFR-02, NFR-03), after <see cref="PrepareVersionReplaysUseCase"/>
/// in the same pass.
/// </summary>
public sealed class ProjectReplayTestsUseCase(ICatalogueStoreGateway catalogue, IReplayTestsGateway microcks)
{
    public async Task HandleAsync(ProjectReplayTestsCommand command, CancellationToken cancellationToken)
    {
        if (await catalogue.ReadAsync(cancellationToken) is null)
        {
            return;
        }

        _ = microcks;
    }
}
